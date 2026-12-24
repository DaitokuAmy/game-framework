using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// 一時表示する Dialog の生成、表示順、結果および解放を管理する
    /// </summary>
    /// <remarks>
    /// 準備キューは要求順に Prefab を取得し、表示キューは準備済みの要求の開閉と入力順を確定する
    /// </remarks>
    public sealed class UIDialogEngine : IDisposable {
        private const int DefaultSortingOrder = 5000;
        private const int SortingOrderStep = 10;

        private abstract class Request {
            internal UIScreenEntry Entry { get; set; }
            internal CancellationToken Token { get; }
            internal bool Closing { get; set; }
            internal bool Dismissed { get; set; }
            internal bool Reuse { get; set; }
            internal Action DetachResult { get; set; }
            internal abstract bool HasResult { get; }

            protected Request(CancellationToken token) {
                Token = token;
            }

            internal abstract void Finish(Exception error);
        }

        private sealed class Request<TResult> : Request {
            private bool _hasResult;
            private TResult _result;
            internal UniTaskCompletionSource<TResult> Completion { get; } = new();

            internal Request(CancellationToken token) : base(token) { }

            internal override bool HasResult => _hasResult;

            internal void SetResult(TResult result) {
                if (!_hasResult && !Closing && !Dismissed) {
                    _hasResult = true;
                    _result = result;
                }
            }

            internal override void Finish(Exception error) {
                if (error != null) {
                    Completion.TrySetException(error);
                }
                else if (Dismissed || Token.IsCancellationRequested) {
                    Completion.TrySetCanceled(Token);
                }
                else {
                    Completion.TrySetResult(_result);
                }
            }
        }

        private readonly IUIScreenPrefabLoader _loader;
        private readonly UIEngineViewHost _host;
        private readonly UIEngineOperations _preparations = new();
        private readonly UIEngineOperations _operations = new();
        private readonly Dictionary<Type, UIScreenEntry> _loadedEntries = new();
        private readonly Dictionary<Type, Func<UIScreenPresenter>> _presenterFactories = new();
        private readonly HashSet<UIScreenEntry> _reserved = new();
        private readonly HashSet<UIScreenEntry> _owned = new();
        private readonly List<Request> _stack = new();
        private readonly int _sortingOrder;
        private readonly UIScreenFocus _focus;
        private bool _disposed;

        /// <summary>
        /// Prefab ローダー、生成先、最背面の描画順を指定して Engine を生成する
        /// </summary>
        /// <param name="loader">ダイアログの Prefab を読み込むローダー</param>
        /// <param name="parent">ダイアログの生成先</param>
        /// <param name="sortingOrder">最背面のダイアログの描画順</param>
        public UIDialogEngine(IUIScreenPrefabLoader loader, Transform parent, int sortingOrder = DefaultSortingOrder)
            : this(loader, parent, sortingOrder, null) {
        }

        /// <summary>
        /// 既定の描画順と共有フォーカスを使うエンジンを構築
        /// </summary>
        /// <param name="loader">ダイアログの Prefab を読み込むローダー</param>
        /// <param name="parent">ダイアログの生成先</param>
        /// <param name="focus">画面の選択履歴を管理するインスタンス</param>
        public UIDialogEngine(IUIScreenPrefabLoader loader, Transform parent, UIScreenFocus focus)
            : this(loader, parent, DefaultSortingOrder, focus) {
        }

        /// <summary>
        /// 共有フォーカス管理を指定して Engine を生成する
        /// </summary>
        /// <param name="loader">ダイアログの Prefab を読み込むローダー</param>
        /// <param name="parent">ダイアログの生成先</param>
        /// <param name="sortingOrder">最背面のダイアログの描画順</param>
        /// <param name="focus">画面の選択履歴を管理するインスタンス</param>
        public UIDialogEngine(IUIScreenPrefabLoader loader, Transform parent, int sortingOrder, UIScreenFocus focus) {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _host = UIScreenEngine.CreateHost(parent, nameof(UIDialogEngine));
            _sortingOrder = sortingOrder;
            _focus = focus ?? new UIScreenFocus();
        }

        /// <summary>
        /// Dialog を先読みし、以降の表示に使う Presenter の生成処理を登録する
        /// </summary>
        /// <typeparam name="TScreen">対応する View 型</typeparam>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <param name="createPresenter">先読みする Presenter を生成する処理</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public UniTask LoadAsync<TScreen, TPresenter>(Func<TPresenter> createPresenter, CancellationToken cancellationToken = default)
            where TScreen : UIScreen
            where TPresenter : UIScreenPresenter<TScreen> {
            UIScreenEntry entry = null;
            return _preparations.Enqueue(Load, cancellationToken, _ => Release(entry));

            IEnumerator Load() {
                if (_loadedEntries.ContainsKey(typeof(TPresenter))) {
                    yield break;
                }

                entry = CreateEntry(createPresenter());
                yield return entry.Load<TScreen>(cancellationToken, initializePresenter: false);
                _loadedEntries.Add(typeof(TPresenter), entry);
                _presenterFactories[typeof(TPresenter)] = createPresenter;
            }
        }

        /// <summary>
        /// 先読み時に登録した Presenter で Dialog を表示し、閉じた後に結果を返す
        /// </summary>
        /// <typeparam name="TScreen">対応する View 型</typeparam>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <typeparam name="TParameters">表示パラメーターの型</typeparam>
        /// <typeparam name="TResult">表示結果の型</typeparam>
        /// <param name="parameter">Presenter に渡す表示パラメーター</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public UniTask<TResult> ShowAsync<TScreen, TPresenter, TParameters, TResult>(
            TParameters parameter, CancellationToken cancellationToken = default)
            where TScreen : UIScreen
            where TPresenter : UIDialogPresenter<TScreen, TParameters, TResult> {
            return ShowAsync<TScreen, TPresenter, TParameters, TResult>(CreatePresenter, parameter, cancellationToken);

            TPresenter CreatePresenter() {
                if (!_presenterFactories.TryGetValue(typeof(TPresenter), out var factory)) {
                    throw new InvalidOperationException($"Dialog '{typeof(TPresenter).Name}' must be loaded before showing it.");
                }

                return (TPresenter)factory();
            }
        }

        /// <summary>
        /// Presenter の生成処理を指定して Dialog を表示し、閉じた後に結果を返す
        /// </summary>
        /// <typeparam name="TScreen">対応する View 型</typeparam>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <typeparam name="TParameters">表示パラメーターの型</typeparam>
        /// <typeparam name="TResult">表示結果の型</typeparam>
        /// <param name="createPresenter">Presenter を生成する処理</param>
        /// <param name="parameter">Presenter に渡す表示パラメーター</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public async UniTask<TResult> ShowAsync<TScreen, TPresenter, TParameters, TResult>(Func<TPresenter> createPresenter,
            TParameters parameter, CancellationToken cancellationToken = default)
            where TScreen : UIScreen
            where TPresenter : UIDialogPresenter<TScreen, TParameters, TResult> {
            var request = new Request<TResult>(cancellationToken);
            await _preparations.Enqueue(Prepare, cancellationToken, _ => Release(request.Entry));
            // 表示前にキャンセルされた場合も、表示キューで予約を解除する
            try {
                await _operations.Enqueue(Show, default, _ => Abort(request));
            }
            catch {
                request.DetachResult?.Invoke();
                throw;
            }

            return await request.Completion.Task;

            IEnumerator Prepare() {
                if (_loadedEntries.TryGetValue(typeof(TPresenter), out var cached) && _reserved.Add(cached)) {
                    request.Entry = cached;
                    request.Reuse = true;
                }
                else {
                    request.Entry = CreateEntry(createPresenter());
                    yield return request.Entry.Load<TScreen>(cancellationToken, initializePresenter: false);
                }
            }

            IEnumerator Show() {
                cancellationToken.ThrowIfCancellationRequested();
                _focus.CaptureCurrent();
                var presenter = (TPresenter)request.Entry.Presenter;
                presenter.ResultReceiver = request.SetResult;
                request.DetachResult = () => presenter.ResultReceiver = null;
                presenter.Configure(parameter);
                yield return request.Entry.InitializePresenter();
                cancellationToken.ThrowIfCancellationRequested();
                _stack.Add(request);
                RefreshStack();
                yield return request.Entry.Show(false, cancellationToken);
                RefreshStack();
                _focus.Show(request.Entry.Screen);
            }
        }

        /// <summary>
        /// 未表示の先読み済み Dialog を解放する
        /// </summary>
        public UniTask UnloadAsync<TPresenter>(CancellationToken cancellationToken = default) where TPresenter : UIScreenPresenter {
            return _preparations.Enqueue(Unload, cancellationToken);

            IEnumerator Unload() {
                if (_loadedEntries.TryGetValue(typeof(TPresenter), out var entry)) {
                    if (_reserved.Contains(entry)) {
                        throw new InvalidOperationException("The loaded dialog is reserved by a show request.");
                    }

                    _loadedEntries.Remove(typeof(TPresenter));
                    Release(entry);
                }

                _presenterFactories.Remove(typeof(TPresenter));
                yield break;
            }
        }

        /// <summary>
        /// 更新を停止する際に、Dialog のロード登録と未使用のリソースを即座に解放する
        /// </summary>
        /// <typeparam name="TPresenter">解放する Dialog の Presenter 型</typeparam>
        public void Unload<TPresenter>() where TPresenter : UIScreenPresenter {
            var presenterType = typeof(TPresenter);
            _presenterFactories.Remove(presenterType);
            if (_loadedEntries.Remove(presenterType, out var entry) && !_reserved.Contains(entry)) {
                Release(entry);
            }
        }

        /// <summary>
        /// 指定した Presenter の先読み済みインスタンスを保持しているかを判定する
        /// </summary>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        public bool IsLoaded<TPresenter>() where TPresenter : UIScreenPresenter {
            return _loadedEntries.ContainsKey(typeof(TPresenter));
        }

        /// <summary>
        /// 最前面の Dialog にキャンセルを要求する
        /// </summary>
        public bool CancelTop() {
            if (_disposed || _stack.Count == 0 || _stack[^1].Closing) {
                return false;
            }

            _stack[^1].Dismissed = true;
            return true;
        }

        /// <summary>
        /// Dialog の View と Presenter を更新し、表示または終了を進める
        /// </summary>
        public void Tick(float deltaTime) {
            if (_disposed) {
                return;
            }

            _host.Tick(deltaTime);
            foreach (var request in _stack.ToArray()) {
                if (!request.Closing && (request.HasResult || request.Dismissed || request.Token.IsCancellationRequested)) {
                    request.Closing = true;
                    CloseAsync(request).Forget();
                }
            }

            _operations.Tick();
            _preparations.Tick();
        }

        /// <summary>
        /// Dialog の View と Presenter を後更新する
        /// </summary>
        public void LateTick(float deltaTime) {
            if (!_disposed) {
                _host.LateTick(deltaTime);
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            var cleanup = new UIEngineCleanup();
            foreach (var request in _stack) {
                request.DetachResult?.Invoke();
            }

            foreach (var entry in _owned.ToArray()) {
                cleanup.Run(() => Release(entry));
            }

            _loadedEntries.Clear();
            _presenterFactories.Clear();
            _reserved.Clear();
            var active = _stack.ToArray();
            _stack.Clear();
            cleanup.Run(() => _focus.SetModalActive(this, false));
            cleanup.Run(_operations.Dispose);
            cleanup.Run(_preparations.Dispose);
            foreach (var request in active) {
                cleanup.Run(() => request.Finish(new OperationCanceledException()));
            }

            cleanup.Run(_host.Dispose);
            if (_host != null) {
                cleanup.Run(() => UnityEngine.Object.Destroy(_host.gameObject));
            }

            cleanup.ThrowIfFailed();
        }

        /// <summary>
        /// Dialog を閉じ、スタックとリソースを更新した後に完了を通知する
        /// </summary>
        private async UniTask CloseAsync(Request request) {
            Exception error = null;
            try {
                await _operations.Enqueue(Close, default, _ => Abort(request));
            }
            catch (Exception exception) {
                error = exception;
            }

            request.Finish(error);

            IEnumerator Close() {
                if (_stack.Contains(request)) {
                    yield return request.Entry.Hide(false, default);
                    _stack.Remove(request);
                    RefreshStack();
                    _focus.Hide(request.Entry.Screen);
                    request.DetachResult?.Invoke();
                    if (request.Reuse) {
                        if (_loadedEntries.TryGetValue(request.Entry.Presenter.GetType(), out var loaded) && loaded == request.Entry) {
                            request.Entry.ReleasePresenter();
                        }
                        else {
                            Release(request.Entry);
                        }

                        _reserved.Remove(request.Entry);
                    }
                    else {
                        Release(request.Entry);
                    }

                }
            }
        }

        /// <summary>
        /// 失敗した表示要求を取り除き、次の要求が使える状態に戻す
        /// </summary>
        private void Abort(Request request) {
            _stack.Remove(request);
            var cleanup = new UIEngineCleanup();
            cleanup.Run(RefreshStack);
            if (request.Entry != null) {
                cleanup.Run(() => _focus.Hide(request.Entry.Screen));
            }
            if (request.Reuse) {
                _reserved.Remove(request.Entry);
            }

            if (request.DetachResult != null) {
                cleanup.Run(request.DetachResult);
                if (request.Reuse) {
                    _loadedEntries.Remove(request.Entry.Presenter.GetType());
                }
            }

            if (!request.Reuse || request.DetachResult != null) {
                cleanup.Run(() => Release(request.Entry));
            }

            cleanup.ThrowIfFailed();
        }

        /// <summary>
        /// Engine が所有する Dialog エントリを生成する
        /// </summary>
        private UIScreenEntry CreateEntry(UIScreenPresenter presenter) {
            var entry = new UIScreenEntry(_loader, _host, _operations, presenter);
            _owned.Add(entry);
            return entry;
        }

        /// <summary>
        /// Engine の所有権と Dialog のリソースを解放する
        /// </summary>
        private void Release(UIScreenEntry entry) {
            if (entry != null && _owned.Remove(entry)) {
                _focus.Hide(entry.Screen);
                entry.Dispose();
            }
        }

        /// <summary>
        /// 画面がこの Engine のホストに属するかを判定する
        /// </summary>
        /// <param name="screen">所属を確認する画面</param>
        /// <returns>この Engine のホストに属する場合は true</returns>
        internal bool OwnsScreen(UIScreen screen) => screen.transform.IsChildOf(_host.transform);

        /// <summary>
        /// Dialog の描画順を設定し、ポインター入力を最前面に限定する
        /// </summary>
        private void RefreshStack() {
            UIScreen frontScreen = null;
            for (var i = 0; i < _stack.Count; i++) {
                var entry = _stack[i].Entry;
                var front = i == _stack.Count - 1 && !_stack[i].Closing && entry.IsShown;
                // グループを持つ画面は、画面内の Explicit リンクで方向入力を制限する
                if (!entry.Screen.TryGetComponent<SelectableNavigationGroup>(out _)) {
                    entry.Screen.Interactable = front;
                }

                entry.Screen.BlocksRaycasts = front;
                if (front) {
                    frontScreen = entry.Screen;
                }
                entry.Screen.transform.SetAsLastSibling();
                var sortingOrder = _sortingOrder + i * SortingOrderStep;
                if (entry.Screen.TryGetComponent<Canvas>(out var canvas)) {
                    canvas.overrideSorting = true;
                    canvas.sortingOrder = sortingOrder;
                }
                ((IUIDialogSortingOrderReceiver)entry.Presenter).SetSortingOrder(sortingOrder);
            }

            _focus.SetModalActive(this, _stack.Count > 0, frontScreen);
        }
    }
}
