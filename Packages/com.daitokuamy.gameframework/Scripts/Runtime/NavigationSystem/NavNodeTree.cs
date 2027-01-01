using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CancellationToken = System.Threading.CancellationToken;
using UnityEngine;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// NavNode構造を管理するツリー
    /// </summary>
    internal sealed class NavNodeTree : ITransitionResolver {
        /// <summary>
        /// 遷移情報
        /// </summary>
        private class TransitionInfo : ITransitionInfo<INavNode> {
            /// <summary>遷移時に閉じるNodeリスト</summary>
            public IReadOnlyList<INavNode> PrevNodes { get; set; }
            /// <summary>遷移時に開くNodeリスト</summary>
            public IReadOnlyList<INavNode> NextNodes { get; set; }
            /// <summary>遷移演出リスト</summary>
            public IReadOnlyList<ITransitionEffect> Effects { get; set; }
            /// <summary>遷移演出アクティブ状態</summary>
            public List<ITransitionEffect> BegunEffects { get; } = new();
            public List<IScreenNode> OpenedScreens { get; } = new();
            public bool PreviousTouched { get; set; }
            public bool Refresh { get; set; }
            public ThreadPriority? LoadingPriority { get; set; }
            public bool Finished { get; set; }
            public INavNode Prev { get; set; }
            public INavNode Next { get; set; }

            /// <inheritdoc/>
            public TransitionDirection Direction { get; set; }
            /// <inheritdoc/>
            public TransitionState State { get; set; }
            /// <inheritdoc/>
            public Exception Exception { get; set; }

            /// <inheritdoc/>
            public event Action<INavNode> FinishedEvent;

            /// <summary>
            /// 終了送信
            /// </summary>
            public void SendFinish() {
                FinishedEvent?.Invoke(Next);
                FinishedEvent = null;
            }
        }

        /// <summary>
        /// プリロード情報
        /// </summary>
        private sealed class WarmUpInfo {
            public INavNode Node;
            public List<NavNodeWarmUpHandle> Handles { get; } = new();
            public Coroutine Work;
            public bool Loaded;
            public bool Initialized;
            public bool Loading;
            public bool Initializing;
            public INavNode Owner;
        }

        private readonly IReadOnlyDictionary<int, INavNode> _nodeMap;
        private readonly List<INavNode> _runningNodes = new();
        private readonly Dictionary<INavNode, WarmUpInfo> _warmUps = new();
        private readonly NavigationEngine _engine;

        private TransitionInfo _transitionInfo;
        private CoroutineRunner _coroutineRunner;
        private readonly List<AsyncOperation> _sceneOperations = new();

        /// <inheritdoc/>
        public INavNode Current => _runningNodes.Count > 0 ? _runningNodes[^1] : null;
        /// <inheritdoc/>
        public bool IsTransitioning => _transitionInfo != null;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="nodeMap">RootNode以下に登録されているNodeのマッピング情報</param>
        /// <param name="engine">Navigation制御用エンジン</param>
        public NavNodeTree(IReadOnlyDictionary<int, INavNode> nodeMap, NavigationEngine engine) {
            _coroutineRunner = new();
            _engine = engine;
            _nodeMap = nodeMap;
        }

        /// <summary>
        /// 廃棄時処理
        /// </summary>
        public void Dispose() {
            var transition = _transitionInfo;
            _transitionInfo = null;
            if (transition != null) {
                transition.State = TransitionState.Canceled;
                transition.Exception = new OperationCanceledException();
                RestoreLoadingPriority(transition);
                EndEffects(transition);
            }

            _coroutineRunner.Dispose();
            _coroutineRunner = null;

            var warmUps = _warmUps.Values.ToArray();
            _warmUps.Clear();
            _runningNodes.Clear();
            var errors = new List<Exception>();
            foreach (var node in _nodeMap.Values.OrderByDescending(GetDisposalDepth)) {
                try {
                    node.Shutdown(TransitionHandle<INavNode>.Empty);
                }
                catch (Exception exception) {
                    errors.Add(exception);
                }
                finally {
                    _engine.DetachUnusedDynamicNode(node);
                }
            }

            foreach (var info in warmUps) {
                if (info.Owner != null) {
                    ((NavNode)info.Node).WarmUpParent = null;
                }

                foreach (var handle in info.Handles) {
                    handle.Fail(new OperationCanceledException());
                }
            }

            transition?.SendFinish();
            if (errors.Count > 0) {
                throw new AggregateException(errors);
            }

            int GetDisposalDepth(INavNode node) {
                return node is NavNode { WarmUpParent: INavNode owner } && node.Parent == null
                    ? GetNodeDepth(owner) + 1
                    : GetNodeDepth(node);
            }
        }

        /// <summary>
        /// 開始済みのシーン操作を完了待ちの対象に登録する
        /// </summary>
        internal AsyncOperation TrackSceneOperation(AsyncOperation operation) {
            _sceneOperations.RemoveAll(pending => pending.isDone);
            if (operation != null) {
                _sceneOperations.Add(operation);
            }

            return operation;
        }

        /// <summary>
        /// 開始済みのシーン操作がすべて終了するまで待つ
        /// </summary>
        private IEnumerator WaitForSceneOperations() {
            while (_sceneOperations.Exists(operation => !operation.isDone)) {
                yield return null;
            }

            _sceneOperations.Clear();
        }

        /// <summary>
        /// 登録済みのノードをIDで取得する
        /// </summary>
        public bool TryGetNode(int nodeId, out INavNode node) => _nodeMap.TryGetValue(nodeId, out node);

        /// <inheritdoc/>
        void ITransitionResolver.Start() {
            _transitionInfo.State = TransitionState.Standby;
            foreach (var effect in _transitionInfo.Effects) {
                _transitionInfo.BegunEffects.Add(effect);
                effect.BeginTransition();
            }

            // 遷移開始時に全部のフォーカスを外す
            foreach (var node in _transitionInfo.PrevNodes) {
                node.SetFocus(false);
            }

            foreach (var node in _runningNodes) {
                node.SetFocus(false);
            }
        }

        /// <inheritdoc/>
        IEnumerator ITransitionResolver.EnterEffectRoutine() {
            yield return new MergedCoroutine(_transitionInfo.Effects.Select(x => x.EnterEffectRoutine()).ToArray());
        }

        /// <inheritdoc/>
        IEnumerator ITransitionResolver.ExitEffectRoutine() {
            yield return new MergedCoroutine(_transitionInfo.Effects.Select(x => x.ExitEffectRoutine()).ToArray());
        }

        /// <inheritdoc/>
        IEnumerator ITransitionResolver.LoadNextRoutine() {
            _transitionInfo.State = TransitionState.Initializing;
            yield return WaitForSceneOperations();

            var handle = new TransitionHandle<INavNode>(_transitionInfo);
            var routines = new List<IEnumerator>();
            var pendingWarmUps = new List<WarmUpInfo>();

            for (var i = 0; i < _transitionInfo.NextNodes.Count; i++) {
                var node = _transitionInfo.NextNodes[i];
                yield return PrepareNodeRoutine(node);
                // 先読み中または先読み済みのロードは共有する
                if (_warmUps.TryGetValue(node, out var warmUp)) {
                    if (warmUp.Work != null) {
                        pendingWarmUps.Add(warmUp);
                        continue;
                    }

                    if (warmUp.Loaded) {
                        continue;
                    }
                }
                
                // 並列ロードしない物は順番にロード
                if (!node.IsParallelLoading) {
                    yield return node.LoadRoutine(handle);
                    continue;
                }

                // 並列ロード可能な物はまとめる
                routines.Add(node.LoadRoutine(handle));
            }

            // 並列読み込み待ち
            yield return new MergedCoroutine(routines);

            // 進行中の先読みを待つ
            foreach (var info in pendingWarmUps) {
                while (info.Work != null) {
                    yield return null;
                }

                if (!info.Loaded) {
                    yield return info.Node.LoadRoutine(handle);
                }
            }

            for (var i = 0; i < _transitionInfo.NextNodes.Count; i++) {
                var node = _transitionInfo.NextNodes[i];
                if (!_warmUps.TryGetValue(node, out var info) || !info.Initialized) {
                    yield return node.InitializeRoutine(handle);
                    if (info != null) {
                        info.Initialized = true;
                    }
                }

                if (info != null) {
                    info.Loaded = true;
                }
            }
        }

        /// <inheritdoc/>
        void ITransitionResolver.ActivateNext() {
            var handle = new TransitionHandle<INavNode>(_transitionInfo);
            for (var i = 0; i < _transitionInfo.NextNodes.Count; i++) {
                _transitionInfo.NextNodes[i].Activate(handle);
            }
        }

        /// <inheritdoc/>
        IEnumerator ITransitionResolver.OpenNextRoutine(bool immediate) {
            _transitionInfo.State = TransitionState.Opening;

            var handle = new TransitionHandle<INavNode>(_transitionInfo);
            for (var i = 0; i < _transitionInfo.NextNodes.Count; i++) {
                if (_transitionInfo.NextNodes[i] is IScreenNode screenNode) {
                    _transitionInfo.OpenedScreens.Add(screenNode);
                    screenNode.PreOpen(handle);
                }
            }

            var routines = new List<IEnumerator>();
            for (var i = 0; i < _transitionInfo.NextNodes.Count; i++) {
                if (_transitionInfo.NextNodes[i] is IScreenNode screenNode) {
                    routines.Add(screenNode.OpenRoutine(handle, immediate));
                }
            }

            yield return new MergedCoroutine(routines);

            for (var i = 0; i < _transitionInfo.NextNodes.Count; i++) {
                if (_transitionInfo.NextNodes[i] is IScreenNode screenNode) {
                    screenNode.PostOpen(handle);
                }
            }
        }

        /// <inheritdoc/>
        IEnumerator ITransitionResolver.ClosePrevRoutine(bool immediate) {
            _transitionInfo.PreviousTouched = true;
            var handle = new TransitionHandle<INavNode>(_transitionInfo);
            for (var i = 0; i < _transitionInfo.PrevNodes.Count; i++) {
                if (_transitionInfo.PrevNodes[i] is IScreenNode screenNode) {
                    screenNode.PreClose(handle);
                }
            }

            var routines = new List<IEnumerator>();
            for (var i = 0; i < _transitionInfo.PrevNodes.Count; i++) {
                if (_transitionInfo.PrevNodes[i] is IScreenNode screenNode) {
                    routines.Add(screenNode.CloseRoutine(handle, immediate));
                }
            }

            yield return new MergedCoroutine(routines);

            for (var i = 0; i < _transitionInfo.PrevNodes.Count; i++) {
                if (_transitionInfo.PrevNodes[i] is IScreenNode screenNode) {
                    screenNode.PostClose(handle);
                }
            }
        }

        /// <inheritdoc/>
        void ITransitionResolver.DeactivatePrev() {
            _transitionInfo.PreviousTouched = true;
            var handle = new TransitionHandle<INavNode>(_transitionInfo);
            for (var i = 0; i < _transitionInfo.PrevNodes.Count; i++) {
                _transitionInfo.PrevNodes[i].Deactivate(handle);
            }
        }

        /// <inheritdoc/>
        void ITransitionResolver.UnloadPrev() {
            _transitionInfo.PreviousTouched = true;
            var handle = new TransitionHandle<INavNode>(_transitionInfo);

            // 終了
            for (var i = 0; i < _transitionInfo.PrevNodes.Count; i++) {
                var node = _transitionInfo.PrevNodes[i];
                if (!_warmUps.TryGetValue(node, out var info) || !info.Initialized) {
                    node.Terminate(handle);
                }
            }

            // アンロード
            for (var i = 0; i < _transitionInfo.PrevNodes.Count; i++) {
                var node = _transitionInfo.PrevNodes[i];
                // 先読みで保持しているノードはアンロードしない
                if (_warmUps.ContainsKey(node)) {
                    continue;
                }

                node.Unload(handle);
                if (_transitionInfo.Refresh && _transitionInfo.NextNodes.Contains(node)) {
                    node.Release();
                }
                else {
                    ReleaseIfUnused(node);
                }
            }
        }

        /// <inheritdoc/>
        void ITransitionResolver.Finish() {
            _transitionInfo.Finished = true;
        }

        /// <summary>
        /// 更新処理
        /// </summary>
        public void Update() {
            ReleaseUnusedWarmUps();
            _coroutineRunner?.Update();

            var runningNodes = _runningNodes.ToArray();
            for (var i = 0; i < runningNodes.Length; i++) {
                runningNodes[i].UpdateAlways();
                if (runningNodes[i].IsActive) {
                    runningNodes[i].Update();
                }
            }
        }

        /// <summary>
        /// 新旧経路の差分を求め、遷移ルーチンを予約する
        /// </summary>
        public TransitionHandle<INavNode> TransitionTo(IReadOnlyList<INavNode> nextPath, NavigationTransitionOptions options, bool back,
            Action<INavNode> setupAction, ITransition transition, IReadOnlyList<ITransitionEffect> effects,
            Action<Exception> finishRoute, CancellationToken ct) {
            var previousPath = _runningNodes.ToArray();
            var sharedCount = 0;
            while (sharedCount < previousPath.Length && sharedCount < nextPath.Count &&
                   previousPath[sharedCount] == nextPath[sharedCount]) {
                sharedCount++;
            }

            if (options.Refresh) {
                var refreshIndex = 0;
                if (options.RefreshBaseNodeId is int baseId) {
                    refreshIndex = nextPath.ToList().FindIndex(node => node.NodeId == baseId);
                    if (refreshIndex < 0) {
                        return new TransitionHandle<INavNode>(new ArgumentException("Refresh base node must be on the destination path."));
                    }
                }

                sharedCount = Math.Min(sharedCount, refreshIndex);
            }

            var info = new TransitionInfo {
                Direction = back ? TransitionDirection.Back : TransitionDirection.Forward,
                Prev = Current,
                Next = nextPath[^1],
                PrevNodes = previousPath.Skip(sharedCount).Reverse().ToArray(),
                NextNodes = nextPath.Skip(sharedCount).ToArray(),
                Effects = effects,
                Refresh = options.Refresh,
                State = TransitionState.Standby
            };
            _transitionInfo = info;
            var handle = new TransitionHandle<INavNode>(info);
            if (transition == null || (options.Refresh && transition is not OutInTransition)) {
                transition = new OutInTransition();
            }
            _coroutineRunner.StartCoroutine(ExecuteTransition(info, previousPath, nextPath, setupAction, transition, options.Immediate, options.Refresh, finishRoute, ct));
            return handle;
        }

        /// <summary>
        /// 遷移を実行し、終了処理と経路の確定を行う
        /// </summary>
        private IEnumerator ExecuteTransition(TransitionInfo info, IReadOnlyList<INavNode> previousPath,
            IReadOnlyList<INavNode> nextPath, Action<INavNode> setupAction, ITransition transition, bool immediate, bool refresh,
            Action<Exception> finishRoute, CancellationToken ct) {
            info.LoadingPriority = Application.backgroundLoadingPriority;
            var hasChanges = info.PrevNodes.Count != 0 || info.NextNodes.Count != 0;
            yield return RunRoutine(ApplyTransition(), ct, exception => info.Exception = exception);
            if (_transitionInfo != info) {
                yield break;
            }

            RestoreLoadingPriority(info);
            yield return WaitForSceneOperations();
            if (info.Exception == null) {
                EndEffects(info, keepInputBlocked: true);
            }

            if (info.Exception == null) {
                TryCleanup(info, () => ReleaseDepartedWarmUps(info.PrevNodes));
            }

            if (info.Exception != null) {
                if (hasChanges) {
                    yield return RunRoutine(RestorePath(info, previousPath), default, exception => {
                        info.Exception = new AggregateException(info.Exception, exception);
                        _runningNodes.RemoveAll(node => info.PrevNodes.Contains(node) || info.NextNodes.Contains(node));
                        foreach (var node in info.PrevNodes.Concat(info.NextNodes).Distinct()) {
                            if (_warmUps.TryGetValue(node, out var warmUp) && !warmUp.Loaded) {
                                TryCleanup(info, () => FailWarmUp(warmUp, exception));
                            }
                        }
                        foreach (var node in info.PrevNodes) {
                            TryCleanup(info, () => node.Shutdown(new TransitionHandle<INavNode>(info)));
                        }

                        TryCleanup(info, () => Current?.SetFocus(true));
                    });
                }
            }
            yield return WaitForSceneOperations();
            EndEffects(info);
            info.State = info.Exception == null ? TransitionState.Completed : TransitionState.Canceled;
            finishRoute(info.Exception);
            _transitionInfo = null;
            info.SendFinish();

            IEnumerator ApplyTransition() {
                setupAction?.Invoke(info.Next);
                if (!hasChanges) {
                    yield break;
                }

                // 遷移中は遷移先を公開する。失敗時は直前の経路へ戻す。
                InvalidateWarmUps(info.PrevNodes.OfType<SceneSessionNodeBase>());
                SetRunningPath(nextPath);
                if (refresh) {
                    InvalidateWarmUps(info.PrevNodes.Concat(info.NextNodes));
                }
                foreach (var node in info.PrevNodes.Concat(info.NextNodes.OfType<SceneSessionNodeBase>())) {
                    transition = node.OverrideTransition(info.Next, transition);
                }

                yield return transition.TransitionRoutine(this, immediate);
                if (!info.Finished) {
                    throw new InvalidOperationException("The transition did not finish.");
                }

                Current?.SetFocus(true);
            }
        }

        /// <summary>
        /// 遷移先のリソースを解放し、遷移元の経路と先読みを復元する
        /// </summary>
        private IEnumerator RestorePath(TransitionInfo info, IReadOnlyList<INavNode> previousPath) {
            var handle = new TransitionHandle<INavNode>(info);
            SetRunningPath(previousPath);
            if (!info.PreviousTouched) {
                foreach (var node in info.NextNodes.Reverse()) {
                    if (!previousPath.Contains(node)) {
                        TryCleanup(info, () => ReleaseIfUnused(node));
                    }
                }

                Current?.SetFocus(true);
                yield break;
            }

            for (var i = info.OpenedScreens.Count - 1; i >= 0; i--) {
                var screen = info.OpenedScreens[i];
                TryCleanup(info, () => screen.PreClose(handle));
                yield return RunRoutine(screen.CloseRoutine(handle, true), default,
                    exception => info.Exception = new AggregateException(info.Exception, exception));
                TryCleanup(info, () => screen.PostClose(handle));
            }

            var resetWarmUps = new List<WarmUpInfo>();
            foreach (var node in info.NextNodes.Reverse().Concat(info.PrevNodes).Distinct()) {
                TryCleanup(info, () => node.Shutdown(handle));
                if (_warmUps.TryGetValue(node, out var warmUp)) {
                    if (warmUp.Work != null) {
                        _coroutineRunner.StopCoroutine(warmUp.Work);
                        warmUp.Work = null;
                    }

                    warmUp.Loaded = false;
                    warmUp.Initialized = false;
                    warmUp.Loading = false;
                    warmUp.Initializing = false;
                    resetWarmUps.Add(warmUp);
                }
            }

            yield return WaitForSceneOperations();
            foreach (var node in info.PrevNodes.Reverse()) {
                yield return PrepareNodeRoutine(node);
                yield return node.LoadRoutine(handle);
                yield return node.InitializeRoutine(handle);
                if (node is IScreenNode screen) {
                    screen.PreOpen(handle);
                    yield return screen.OpenRoutine(handle, true);
                    screen.PostOpen(handle);
                }

                node.Activate(handle);
                if (_warmUps.TryGetValue(node, out var infoForNode)) {
                    infoForNode.Loaded = true;
                    infoForNode.Initialized = true;
                }
            }

            Current?.SetFocus(true);
            foreach (var warmUp in resetWarmUps.OrderBy(GetWarmUpDepth)) {
                if (!warmUp.Node.IsActive && warmUp.Handles.Any(request => !request.IsReleased)) {
                    yield return RunRoutine(WarmUpRoutine(warmUp), default, exception => FailWarmUp(warmUp, exception));
                }
            }
        }

        /// <summary>
        /// 現在の経路として参照するノード列を更新する
        /// </summary>
        private void SetRunningPath(IReadOnlyList<INavNode> path) {
            _runningNodes.Clear();
            _runningNodes.AddRange(path);
        }

        /// <summary>
        /// コルーチンを進め、例外またはキャンセルを呼び出し元へ通知する
        /// </summary>
        private static IEnumerator RunRoutine(IEnumerator routine, CancellationToken ct, Action<Exception> onError) {
            var coroutine = new Coroutine(routine);
            while (true) {
                bool running;
                try {
                    ct.ThrowIfCancellationRequested();
                    running = coroutine.MoveNext();
                }
                catch (Exception exception) {
                    onError(exception);
                    yield break;
                }

                if (!running) {
                    yield break;
                }

                yield return null;
            }
        }

        /// <summary>
        /// 後始末を実行し、例外を遷移結果に記録する
        /// </summary>
        private static void TryCleanup(TransitionInfo info, Action action) {
            try {
                action();
            }
            catch (Exception exception) {
                info.Exception = info.Exception == null ? exception : new AggregateException(info.Exception, exception);
            }
        }

        /// <summary>
        /// 遷移前のバックグラウンド読み込み優先度に戻す
        /// </summary>
        private static void RestoreLoadingPriority(TransitionInfo info) {
            if (info.LoadingPriority is ThreadPriority priority) {
                Application.backgroundLoadingPriority = priority;
                info.LoadingPriority = null;
            }
        }

        /// <summary>
        /// 開始済みの演出を終了し、必要に応じて入力ブロックを保持する
        /// </summary>
        private static void EndEffects(TransitionInfo info, bool keepInputBlocked = false) {
            foreach (var effect in info.BegunEffects.ToArray()) {
                if (keepInputBlocked && effect is ITransitionInputBlocker) {
                    continue;
                }

                info.BegunEffects.Remove(effect);
                TryCleanup(info, effect.EndTransition);
            }
        }

        /// <summary>
        /// カレントNodeの階層に特定のNavNode型が存在するかチェック
        /// ※カレントもチェック対象
        /// </summary>
        public bool CheckNodeTypeInParent<T>()
            where T : INavNode {
            var searchType = typeof(T);
            var node = Current;
            while (node != null) {
                if (searchType.IsAssignableFrom(node.GetType())) {
                    return true;
                }

                node = node.Parent;
            }

            return false;
        }

        /// <summary>
        /// カレントNodeの階層の中で特定の型のNodeを取得
        /// ※カレントもチェック対象
        /// </summary>
        public T GetNodeInParent<T>()
            where T : INavNode {
            var searchType = typeof(T);
            var node = Current;
            while (node != null) {
                if (searchType.IsAssignableFrom(node.GetType())) {
                    return (T)node;
                }

                node = node.Parent;
            }

            return default;
        }

        /// <summary>
        /// 特定Nodeの階層の中で特定の型のNodeを取得
        /// ※指定Nodeもチェック対象
        /// </summary>
        public T GetNodeInParent<T>(int targetNodeId)
            where T : INavNode {
            if (!_nodeMap.TryGetValue(targetNodeId, out var node)) {
                return default;
            }
            
            var searchType = typeof(T);
            while (node != null) {
                if (searchType.IsAssignableFrom(node.GetType())) {
                    return (T)node;
                }

                node = node.Parent;
            }

            return default;
        }

        /// <summary>
        /// 子要素の含まれている該当Node型のNodeIdを検索
        /// </summary>
        public bool TryGetChildNodeId<TNode>(out int nodeId)
            where TNode : INavNode {
            bool TryGet(Type foundType, INavNode node, out int id) {
                id = 0;
                
                if (node == null) {
                    return false;
                }
                
                for (var i = 0; i < node.Children.Count; i++) {
                    var child = node.Children[i];
                    if (foundType.IsAssignableFrom(child.GetType())) {
                        id = child.NodeId;
                        return true;
                    }
                    
                    if (TryGet(foundType, child, out id)) {
                        return true;
                    }
                }

                return false;
            }
            
            return TryGet(typeof(TNode), Current, out nodeId);
        }

        /// <summary>
        /// 対象ノードの先読みを予約して保持ハンドルを返す
        /// </summary>
        public NavNodeWarmUpHandle WarmUp(INavNode node, INavNode owner, NavNodeWarmUpLevel level, CancellationToken ct) {
            var handle = new NavNodeWarmUpHandle(node.NodeId, level, ct, ReleaseWarmUp);
            if (!_warmUps.TryGetValue(node, out var info)) {
                info = new WarmUpInfo { Node = node, Owner = owner, Loaded = node.IsActive, Initialized = node.IsActive };
                _warmUps.Add(node, info);
                if (owner != null) {
                    ((NavNode)node).WarmUpParent = owner;
                }
            }

            info.Handles.Add(handle);
            if (info.Work == null) {
                info.Work = _coroutineRunner.StartCoroutine(RunRoutine(WarmUpRoutine(info), default, error => FailWarmUp(info, error)),
                    () => info.Work = null);
            }

            return handle;
        }

        /// <summary>
        /// 対象ノードの先読みを所有するノードを取得する
        /// </summary>
        internal INavNode GetWarmUpOwner(INavNode node) => _warmUps.TryGetValue(node, out var info) ? info.Owner : null;

        /// <summary>
        /// 対象ノードをロードし、要求に応じて初期化まで行う
        /// </summary>
        private IEnumerator WarmUpRoutine(WarmUpInfo info) {
            yield return PreparePathRoutine(info.Owner ?? info.Node);
            yield return PrepareNodeRoutine(info.Node);
            var handle = TransitionHandle<INavNode>.Empty;
            if (!info.Loaded) {
                info.Loading = true;
                yield return info.Node.LoadRoutine(handle);
                info.Loading = false;
                info.Loaded = true;
            }

            if (!info.Initialized && info.Handles.Any(x => !x.IsReleased && x.Level == NavNodeWarmUpLevel.Initialized)) {
                info.Initializing = true;
                yield return info.Node.InitializeRoutine(handle);
                info.Initializing = false;
                info.Initialized = true;
            }

            foreach (var request in info.Handles.ToArray()) {
                if (!request.IsReleased) {
                    request.Complete();
                }
            }
        }

        /// <summary>
        /// 指定された先読みハンドルの保持を解放する
        /// </summary>
        private void ReleaseWarmUp(NavNodeWarmUpHandle handle) {
            handle.Fail(new OperationCanceledException());
            if (!IsTransitioning && _coroutineRunner != null && _nodeMap.TryGetValue(handle.NodeId, out var node) &&
                _warmUps.TryGetValue(node, out var info) && info.Work == null) {
                ConvergeWarmUp(info);
            }
        }

        /// <summary>
        /// キャンセル済みの要求と不要になった先読みを処理する
        /// </summary>
        private void ReleaseUnusedWarmUps() {
            foreach (var info in _warmUps.Values.ToArray()) {
                foreach (var handle in info.Handles.ToArray()) {
                    if (handle.Cancellation.IsCancellationRequested) {
                        handle.Fail(new OperationCanceledException(handle.Cancellation));
                    }
                }

                if (!IsTransitioning || info.Work != null && info.Handles.All(handle => handle.IsReleased)) {
                    ConvergeWarmUp(info);
                }
            }
        }

        /// <summary>
        /// 残りの保持要求に合わせて先読みの状態を調整する
        /// </summary>
        private void ConvergeWarmUp(WarmUpInfo info) {
            info.Handles.RemoveAll(handle => handle.IsReleased);
            if (info.Handles.Count == 0) {
                if (info.Work != null) {
                    _coroutineRunner.StopCoroutine(info.Work);
                    info.Work = null;
                }

                RemoveWarmUp(info);
            }
            else if (info.Work == null && info.Initialized && !_runningNodes.Contains(info.Node) &&
                     info.Handles.All(handle => handle.Level == NavNodeWarmUpLevel.Loaded)) {
                info.Node.Terminate(TransitionHandle<INavNode>.Empty);
                info.Initialized = false;
            }
        }

        /// <summary>
        /// 先読みのリソースを解放し、保持ハンドルに失敗理由を通知する
        /// </summary>
        private void FailWarmUp(WarmUpInfo info, Exception exception) {
            var handles = info.Handles.ToArray();
            try {
                RemoveWarmUp(info);
            }
            catch (Exception cleanupError) {
                exception = new AggregateException(exception, cleanupError);
            }

            foreach (var handle in handles) {
                handle.Fail(exception);
            }
        }

        /// <summary>
        /// 先読みの登録を解除し、不要になったリソースを解放する
        /// </summary>
        private void RemoveWarmUp(WarmUpInfo info) {
            _warmUps.Remove(info.Node);
            if (info.Owner != null) {
                ((NavNode)info.Node).WarmUpParent = null;
            }

            if (info.Node.IsActive) {
                return;
            }

            var handle = TransitionHandle<INavNode>.Empty;
            if (info.Initialized || info.Initializing) {
                info.Node.Terminate(handle);
            }

            if (info.Loaded || info.Loading) {
                info.Node.Unload(handle);
                info.Loaded = false;
            }

            ReleaseUnusedPath(info.Node);
            if (info.Owner != null) {
                ReleaseUnusedPath(info.Owner);
            }

            _engine.DetachUnusedDynamicNode(info.Node);
        }

        /// <summary>
        /// 遷移元で閉じたノードが所有する先読みを解放する
        /// </summary>
        private void ReleaseDepartedWarmUps(IReadOnlyList<INavNode> departed) {
            foreach (var info in _warmUps.Values.ToArray()) {
                if (info.Owner == null || !departed.Contains(info.Owner) || _runningNodes.Contains(info.Owner)) {
                    continue;
                }

                foreach (var handle in info.Handles.ToArray()) {
                    handle.Fail(new OperationCanceledException("The warm-up owner was closed."));
                }

                ConvergeWarmUp(info);
            }
        }

        /// <summary>
        /// 再構築する経路に依存する先読みを失効させる
        /// </summary>
        private void InvalidateWarmUps(IEnumerable<INavNode> nodes) {
            var invalidated = new HashSet<INavNode>(nodes);
            foreach (var info in _warmUps.Values.OrderByDescending(GetWarmUpDepth).ToArray()) {
                for (var node = info.Node; node != null; node = node == info.Node ? info.Owner ?? node.Parent : node.Parent) {
                    if (!invalidated.Contains(node)) {
                        continue;
                    }

                    foreach (var handle in info.Handles.ToArray()) {
                        handle.Fail(new OperationCanceledException("The warm-up path is being refreshed."));
                    }

                    ConvergeWarmUp(info);
                    break;
                }
            }
        }

        /// <summary>
        /// WarmUp 対象までのシーンと Installer を親から順に準備し、各ノードを Standby にする
        /// </summary>
        /// <param name="node">準備する経路の末端ノード</param>
        private IEnumerator PreparePathRoutine(INavNode node) {
            var path = new List<INavNode>();
            var current = node;
            while (current != null) {
                path.Add(current);
                current = current.Parent;
            }

            for (var i = path.Count - 1; i >= 0; i--) {
                yield return PrepareNodeRoutine(path[i]);
            }
        }

        /// <summary>
        /// 登録に必要な実体を準備してから Resolver を構築する
        /// </summary>
        /// <param name="node">準備するノード</param>
        private IEnumerator PrepareNodeRoutine(INavNode node) {
            if (node is SessionNode session) {
                yield return session.PrepareRoutine(_engine);
            }

            node.Standby(_engine);
        }

        /// <summary>
        /// 指定ノードから親方向へ不要な runtime を解放する
        /// </summary>
        private void ReleaseUnusedPath(INavNode node) {
            var current = node;
            while (current != null) {
                ReleaseIfUnused(current);
                current = current.Parent;
            }
        }

        /// <summary>
        /// 未使用なら node の runtime を解放する
        /// </summary>
        private void ReleaseIfUnused(INavNode node) {
            if (IsRequired(node)) {
                return;
            }

            node.Release();
        }

        /// <summary>
        /// node がまだ必要かどうか
        /// </summary>
        internal bool IsOnCurrentPath(INavNode node) => _runningNodes.Contains(node);

        /// <summary>
        /// 現在の経路または先読みでノードが必要か判定する
        /// </summary>
        internal bool IsRequired(INavNode node) {
            if (_runningNodes.Contains(node)) {
                return true;
            }

            foreach (var info in _warmUps.Values) {
                if (info.Handles.All(handle => handle.IsReleased)) {
                    continue;
                }

                var current = info.Node;
                while (current != null) {
                    if (current == node) {
                        return true;
                    }

                    current = current == info.Node ? info.Owner ?? current.Parent : current.Parent;
                }
            }

            return false;
        }

        /// <summary>
        /// 先読みの解放順を決めるために所有経路上の深さを求める
        /// </summary>
        private static int GetWarmUpDepth(WarmUpInfo info) {
            return info.Owner != null ? GetNodeDepth(info.Owner) + 1 : GetNodeDepth(info.Node);
        }

        /// <summary>
        /// ノードの深さを取得する
        /// </summary>
        private static int GetNodeDepth(INavNode node) {
            var depth = 0;
            var current = node;
            while (current != null) {
                depth++;
                current = current.Parent;
            }

            return depth;
        }
    }
}
