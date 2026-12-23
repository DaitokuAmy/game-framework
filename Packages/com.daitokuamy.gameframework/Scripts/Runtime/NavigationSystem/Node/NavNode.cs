using System;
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

        /// <summary>先読みの依存解決に使う親ノード</summary>
        internal INavNode WarmUpParent { get; set; }

        private IDisposable _ownedServices;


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

        /// <inheritdoc/>
#if USE_VCONTAINER
        public IObjectResolver Resolver { get; private set; }
#else
        public IServiceResolver Resolver { get; private set; }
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

        /// <inheritdoc/>
        void INavNode.Setup(int nodeId, INavNode parent) {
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
            AttachEngine(engine);
            if (_standbyScope != null) {
                return;
            }

            PrepareServices(engine);
            _standbyScope = new DisposableScope();
            OnServicesReady();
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
            SetPreparedObjectsActive(true);
            Activate(handle, _activateScope);
        }

        /// <inheritdoc/>
        void INavNode.UpdateAlways() {
            if (_standbyScope != null) {
                UpdateAlways();
            }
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
                SetPreparedObjectsActive(false);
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
            if (_standbyScope == null && Engine == null) {
                return;
            }

            try {
                Release();
            }
            finally {
                var scope = _standbyScope;
                _standbyScope = null;
                var owner = _ownedServices;
                _ownedServices = null;
                Resolver = null;
                try {
                    using (scope) {
                        owner?.Dispose();
                    }
                }
                finally {
                    try {
                        ReleasePreparation();
                    }
                    finally {
                        Engine = null;
                    }
                }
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

        /// <summary>
        /// 選択されたサービスコンテナからサービスを取得する
        /// </summary>
        protected T Resolve<T>() where T : class => Resolver.Resolve<T>();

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

        /// <summary>
        /// シーンや Prefab の準備に使用するエンジンを割り当てる
        /// </summary>
        /// <param name="engine">遷移を管理するエンジン</param>
        private protected void AttachEngine(NavigationEngine engine) => Engine = engine;

        /// <summary>
        /// サービスの解決が可能になった後、Standby の前に初期化を行う
        /// </summary>
        private protected virtual void OnServicesReady() { }

        /// <summary>
        /// 準備時に生成したオブジェクトの有効状態をノードに合わせる
        /// </summary>
        /// <param name="active">オブジェクトを有効にする場合は true</param>
        private protected virtual void SetPreparedObjectsActive(bool active) { }

        /// <summary>
        /// サービスの解放後に準備済みのリソースを解放する
        /// </summary>
        private protected virtual void ReleasePreparation() { }

#if USE_VCONTAINER
        /// <summary>
        /// このノードが所有する VContainer の子スコープを必要に応じて作成する
        /// </summary>
        private protected virtual IObjectResolver CreateOwnedObjectResolver(IObjectResolver parentResolver) => null;
#else
        /// <summary>
        /// このノードが所有するサービスの解決口と破棄対象を作成する
        /// </summary>
        private protected virtual (IServiceResolver Resolver, IDisposable Owner) CreateOwnedServices(IServiceResolver parentResolver) => default;
#endif

        /// <summary>
        /// 選択されたコンテナでサービスの解決口を準備する
        /// </summary>
        private void PrepareServices(NavigationEngine engine) {
            var parentSession = FindParentSession();
            var parentResolver = parentSession == null ? engine.ExternalResolver : parentSession.Resolver;
#if USE_VCONTAINER
            var scope = CreateOwnedObjectResolver(parentResolver);
            _ownedServices = scope;
            Resolver = scope ?? parentResolver;
            Resolver?.Inject(this);
#else
            var (resolver, owner) = CreateOwnedServices(parentResolver);
            _ownedServices = owner;
            Resolver = resolver ?? parentResolver;
#endif
        }

        /// <summary>
        /// WarmUp の所有者または現在の親から最も近い Session を取得する
        /// </summary>
        private INavNode FindParentSession() {
            for (var parent = WarmUpParent ?? _parent; parent != null; parent = parent.Parent) {
                if (parent is ISessionNode) {
                    return parent;
                }
            }

            return null;
        }
    }
}
