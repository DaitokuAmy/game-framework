using System.Collections;
using System.Collections.Generic;

#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// NavNode基底
    /// </summary>
    public abstract class NavNode : INavNode {
        private readonly List<INavNode> _children = new();

        private DisposableScope _standbyScope;
        private DisposableScope _loadScope;
        private DisposableScope _initializeScope;
        private DisposableScope _activateScope;
        private int _nodeId;
        private INavNode _parent;

        internal INavNode WarmUpParent { get; set; }

#if USE_VCONTAINER
        private IObjectResolver _parentObjectResolver;
        private IObjectResolver _ownedObjectResolver;
#endif

        /// <inheritdoc/>
        bool INavNode.IsParallelLoading => IsParallelLoading;
        /// <inheritdoc/>
        int INavNode.NodeId => _nodeId;
        /// <inheritdoc/>
        INavNode INavNode.Parent => _parent;
        /// <inheritdoc/>
        IReadOnlyList<INavNode> INavNode.Children => _children;
        /// <inheritdoc/>
        bool INavNode.IsActive => _activateScope != null;

        /// <summary>Loadを並列で実行可能か</summary>
        protected virtual bool IsParallelLoading => true;

#if USE_VCONTAINER
        /// <summary>VContainer用のResolver</summary>
        public IObjectResolver ObjectResolver { get; private set; }
#endif

        /// <summary>Navigation制御用エンジン</summary>
        protected NavigationEngine Engine { get; private set; }

        /// <inheritdoc/>
        void INavNode.SetFocus(bool focus) {
            SetFocus(focus);
        }

        /// <inheritdoc/>
        ITransition INavNode.OverrideTransition(INavNode nextNode, ITransition transition) {
            return OverrideTransition(nextNode, transition);
        }

#if USE_VCONTAINER
        /// <inheritdoc/>
        void INavNode.Setup(int nodeId, INavNode parent, IObjectResolver parentObjectResolver) {
#else
        /// <inheritdoc/>
        void INavNode.Setup(int nodeId, INavNode parent) {
#endif
#if USE_VCONTAINER
            _parentObjectResolver = parentObjectResolver;
#endif
            SetNavigationParent(nodeId, parent);
        }

        /// <summary>
        /// ノードを経路内の親に接続する
        /// </summary>
        internal void SetNavigationParent(int nodeId, INavNode parent) {
            _nodeId = nodeId;

            if (_parent is NavNode prevParentNode) {
                prevParentNode._children.Remove(this);
            }

            _parent = parent;
            if (_parent is NavNode parentNode) {
                parentNode._children.Add(this);
            }

        }

        /// <inheritdoc/>
        void INavNode.Standby(NavigationEngine engine) {
            Engine = engine;
            if (_standbyScope != null) {
                return;
            }

#if USE_VCONTAINER
            var parentResolver = FindParentObjectResolver();
            _ownedObjectResolver = CreateOwnedObjectResolver(parentResolver);
            ObjectResolver = _ownedObjectResolver ?? parentResolver;
            ObjectResolver?.Inject(this);
#endif

            _standbyScope = new DisposableScope();
            Standby(_standbyScope);
        }

        /// <inheritdoc/>
        IEnumerator INavNode.LoadRoutine(TransitionHandle<INavNode> handle) {
            _loadScope = new DisposableScope();
            yield return LoadRoutine(handle, _loadScope);
        }

        /// <inheritdoc/>
        IEnumerator INavNode.InitializeRoutine(TransitionHandle<INavNode> handle) {
            _initializeScope = new DisposableScope();
            yield return InitializeRoutine(handle, _initializeScope);
        }

        /// <inheritdoc/>
        void INavNode.Activate(TransitionHandle<INavNode> handle) {
            _activateScope = new DisposableScope();
            Activate(handle, _activateScope);
        }

        /// <inheritdoc/>
        void INavNode.UpdateAlways() {
            UpdateAlways();
        }

        /// <inheritdoc/>
        void INavNode.Update() {
            Update();
        }

        /// <inheritdoc/>
        void INavNode.Deactivate(TransitionHandle<INavNode> handle) {
            var scope = _activateScope;
            try {
                Deactivate(handle);
            }
            finally {
                _activateScope = null;
                scope?.Dispose();
            }
        }

        /// <inheritdoc/>
        void INavNode.Terminate(TransitionHandle<INavNode> handle) {
            var scope = _initializeScope;
            try {
                Terminate(handle);
            }
            finally {
                _initializeScope = null;
                scope?.Dispose();
            }
        }

        /// <inheritdoc/>
        void INavNode.Unload(TransitionHandle<INavNode> handle) {
            var scope = _loadScope;
            try {
                Unload(handle);
            }
            finally {
                _loadScope = null;
                scope?.Dispose();
            }
        }

        /// <inheritdoc/>
        void INavNode.Release() {
            if (_standbyScope == null && Engine == null
#if USE_VCONTAINER
                && ObjectResolver == null
#endif
               ) {
                return;
            }

            try {
                Release();
            }
            finally {
                var scope = _standbyScope;
                _standbyScope = null;
                Engine = null;
#if USE_VCONTAINER
                var resolver = _ownedObjectResolver;
                _ownedObjectResolver = null;
                ObjectResolver = null;
                try {
                    resolver?.Dispose();
                }
                finally {
                    scope?.Dispose();
                }
#else
                scope?.Dispose();
#endif
            }
        }

        /// <inheritdoc/>
        void INavNode.Shutdown(TransitionHandle<INavNode> handle) {
            Shutdown(handle);

            if (_activateScope != null) {
                ((INavNode)this).Deactivate(handle);
            }

            if (_initializeScope != null) {
                ((INavNode)this).Terminate(handle);
            }

            if (_loadScope != null) {
                ((INavNode)this).Unload(handle);
            }

            ((INavNode)this).Release();
        }

        /// <summary>
        /// フォーカス状態の設定
        /// </summary>
        /// <param name="focus">フォーカス状態</param>
        protected virtual void SetFocus(bool focus) { }

        /// <summary>
        /// 遷移方法を上書きする場合の処理
        /// </summary>
        /// <param name="nextNode">遷移先のNode</param>
        /// <param name="transition">現在の遷移方式</param>
        protected virtual ITransition OverrideTransition(INavNode nextNode, ITransition transition) {
            return transition;
        }

        /// <summary>
        /// スタンバイ処理
        /// </summary>
        protected virtual void Standby(IScope scope) { }

#if USE_VCONTAINER
        /// <summary>
        /// このノードが所有する Resolver を必要に応じて作成する
        /// </summary>
        internal virtual IObjectResolver CreateOwnedObjectResolver(IObjectResolver parentResolver) => null;

        /// <summary>
        /// WarmUp の所有者または現在の親から最も近い Session の Resolver を取得する
        /// </summary>
        private IObjectResolver FindParentObjectResolver() {
            for (var parent = WarmUpParent ?? _parent; parent != null; parent = parent.Parent) {
                if (parent is ISessionNode) {
                    return parent.ObjectResolver;
                }
            }

            return _parentObjectResolver;
        }
#endif

        /// <summary>
        /// 読み込み処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        /// <param name="scope">読み込みスコープ</param>
        protected virtual IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield break;
        }

        /// <summary>
        /// 初期化処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        /// <param name="scope">初期化スコープ</param>
        protected virtual IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield break;
        }

        /// <summary>
        /// アクティブ化処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        /// <param name="scope">アクティブスコープ</param>
        protected virtual void Activate(TransitionHandle<INavNode> handle, IScope scope) { }

        /// <summary>
        /// アクティブ状態に関係なく常時呼ばれる更新
        /// </summary>
        protected virtual void UpdateAlways() { }

        /// <summary>
        /// アクティブ状態のときだけ呼ばれる更新
        /// </summary>
        protected virtual void Update() { }

        /// <summary>
        /// 非アクティブ化処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        protected virtual void Deactivate(TransitionHandle<INavNode> handle) { }

        /// <summary>
        /// 終了処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        protected virtual void Terminate(TransitionHandle<INavNode> handle) { }

        /// <summary>
        /// アンロード処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        protected virtual void Unload(TransitionHandle<INavNode> handle) { }

        /// <summary>
        /// 解放処理
        /// </summary>
        protected virtual void Release() { }

        /// <summary>
        /// Release 状態になるまで安全に強制終了する
        /// </summary>
        protected virtual void Shutdown(TransitionHandle<INavNode> handle) { }
    }
}
