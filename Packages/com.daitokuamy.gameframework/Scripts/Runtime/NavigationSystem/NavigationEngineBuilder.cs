using System;
using System.Collections.Generic;

#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// Node構築用のインターフェース
    /// </summary>
    internal interface INavNodeBuilder {
        /// <summary>保持しているNavNode</summary>
        INavNode Node { get; }

        /// <summary>
        /// ビルド処理
        /// </summary>
        /// <param name="parentNode">登録親のNode</param>
        /// <param name="nodeMap">KeyValue登録用の辞書</param>
        void Build(INavNode parentNode, Dictionary<int, INavNode> nodeMap);
    }

    /// <summary>
    /// SessionNode用のBuilder
    /// </summary>
    public sealed class SessionNodeBuilder : INavNodeBuilder {
        private readonly int _nodeId;
        private readonly ISessionNode _sessionNode;
        private readonly List<INavNodeBuilder> _childBuilders = new();

        /// <inheritdoc/>
        INavNode INavNodeBuilder.Node => _sessionNode;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        internal SessionNodeBuilder(int nodeId, ISessionNode sessionNode, Action<SessionNodeBuilder> buildAction = null) {
            _nodeId = nodeId;
            _sessionNode = sessionNode;
            buildAction?.Invoke(this);
        }

        /// <inheritdoc/>
        void INavNodeBuilder.Build(INavNode parentNode, Dictionary<int, INavNode> nodeMap) => Build(parentNode, nodeMap);

        /// <summary>
        /// Session と子ノードを登録する
        /// </summary>
        internal void Build(INavNode parentNode, Dictionary<int, INavNode> nodeMap) {
            if (!nodeMap.TryAdd(_nodeId, _sessionNode)) {
                throw new InvalidOperationException($"Node id <{_nodeId}:{_sessionNode.GetType()}> is already registered.");
            }

            _sessionNode.Setup(_nodeId, parentNode);

            foreach (var child in _childBuilders) {
                child.Build(_sessionNode, nodeMap);
            }
        }

        /// <summary>
        /// SessionNodeの追加
        /// </summary>
        /// <param name="nodeId">登録するNode識別用Id</param>
        /// <param name="buildAction">子要素を追加するためのアクション</param>
        public SessionNodeBuilder AddSession<TNode>(int nodeId, Action<SessionNodeBuilder> buildAction = null)
            where TNode : ISessionNode, new() {
            return AddSession(nodeId, static () => new TNode(), buildAction);
        }

        /// <summary>
        /// ファクトリで生成したSessionNodeを登録する
        /// </summary>
        /// <param name="nodeId">登録するノードID</param>
        /// <param name="createNode">登録時にノードを生成するファクトリ</param>
        /// <param name="buildAction">子ノードを登録する処理</param>
        public SessionNodeBuilder AddSession(int nodeId, Func<ISessionNode> createNode, Action<SessionNodeBuilder> buildAction = null) {
            if (createNode == null) {
                throw new ArgumentNullException(nameof(createNode));
            }

            var child = new SessionNodeBuilder(nodeId, createNode() ?? throw new InvalidOperationException("The node factory returned null."), buildAction);
            _childBuilders.Add(child);
            return this;
        }

        /// <summary>
        /// ScreenNodeの追加
        /// </summary>
        /// <param name="nodeId">登録するNode識別用Id</param>
        /// <param name="buildAction">子要素を追加するためのアクション</param>
        public SessionNodeBuilder AddScreen<TNode>(int nodeId, Action<ScreenNodeBuilder> buildAction = null)
            where TNode : IScreenNode, new() {
            return AddScreen(nodeId, static () => new TNode(), buildAction);
        }

        /// <summary>
        /// ファクトリで生成したScreenNodeを登録する
        /// </summary>
        /// <param name="nodeId">登録するノードID</param>
        /// <param name="createNode">登録時にノードを生成するファクトリ</param>
        /// <param name="buildAction">子ノードを登録する処理</param>
        public SessionNodeBuilder AddScreen(int nodeId, Func<IScreenNode> createNode, Action<ScreenNodeBuilder> buildAction = null) {
            if (createNode == null) {
                throw new ArgumentNullException(nameof(createNode));
            }

            var child = new ScreenNodeBuilder(nodeId, createNode() ?? throw new InvalidOperationException("The node factory returned null."), buildAction);
            _childBuilders.Add(child);
            return this;
        }
    }

    /// <summary>
    /// ScreenNode用のBuilder
    /// </summary>
    public sealed class ScreenNodeBuilder : INavNodeBuilder {
        private readonly int _nodeId;
        private readonly IScreenNode _screenNode;
        private readonly List<INavNodeBuilder> _childBuilders = new();

        /// <inheritdoc/>
        INavNode INavNodeBuilder.Node => _screenNode;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        internal ScreenNodeBuilder(int nodeId, IScreenNode screenNode, Action<ScreenNodeBuilder> buildAction = null) {
            _nodeId = nodeId;
            _screenNode = screenNode;
            buildAction?.Invoke(this);
        }

        /// <inheritdoc/>
        void INavNodeBuilder.Build(INavNode parentNode, Dictionary<int, INavNode> nodeMap) {
            if (!nodeMap.TryAdd(_nodeId, _screenNode)) {
                throw new InvalidOperationException($"Node id <{_nodeId}:{_screenNode.GetType()}> is already registered.");
            }

            _screenNode.Setup(_nodeId, parentNode);

            foreach (var child in _childBuilders) {
                child.Build(_screenNode, nodeMap);
            }
        }

        /// <summary>
        /// ScreenNodeの追加
        /// </summary>
        /// <param name="nodeId">登録するNode識別用Id</param>
        /// <param name="buildAction">子要素を追加するためのアクション</param>
        public ScreenNodeBuilder AddScreen<TNode>(int nodeId, Action<ScreenNodeBuilder> buildAction = null)
            where TNode : IScreenNode, new() {
            return AddScreen(nodeId, static () => new TNode(), buildAction);
        }

        /// <summary>
        /// ファクトリで生成したScreenNodeを登録する
        /// </summary>
        /// <param name="nodeId">登録するノードID</param>
        /// <param name="createNode">登録時にノードを生成するファクトリ</param>
        /// <param name="buildAction">子ノードを登録する処理</param>
        public ScreenNodeBuilder AddScreen(int nodeId, Func<IScreenNode> createNode, Action<ScreenNodeBuilder> buildAction = null) {
            if (createNode == null) {
                throw new ArgumentNullException(nameof(createNode));
            }

            var child = new ScreenNodeBuilder(nodeId, createNode() ?? throw new InvalidOperationException("The node factory returned null."), buildAction);
            _childBuilders.Add(child);
            return this;
        }
    }

    /// <summary>
    /// NavigationSystemのBuilder
    /// </summary>
    public sealed class NavigationEngineBuilder {
        private readonly Dictionary<int, (Func<NavNode> Create, int? AllowedAncestorId)> _dynamicNodes = new();

        private SessionNodeBuilder _rootSessionBuilder;
        private INavigationRouter _router;
#if !USE_VCONTAINER
        private Func<IServiceResolver, Action<IServiceRegistry>, (IServiceResolver Resolver, IDisposable Owner)> _sessionContainerFactory;
#endif
        private bool _built;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        private NavigationEngineBuilder() {
        }

        /// <summary>
        /// ビルダーの生成
        /// </summary>
        public static NavigationEngineBuilder Create() {
            return new NavigationEngineBuilder();
        }

        /// <summary>
        /// ライフサイクルを表すツリー構造の生成
        /// </summary>
        /// <param name="nodeId">登録するNode識別用Id</param>
        /// <param name="buildAction">子要素を登録するためのアクション</param>
        public NavigationEngineBuilder SetRoot<TNode>(int nodeId, Action<SessionNodeBuilder> buildAction = null)
            where TNode : ISessionNode, new() {
            return SetRoot(nodeId, static () => new TNode(), buildAction);
        }

        /// <summary>
        /// ファクトリで生成した最上位 Session を登録する
        /// </summary>
        /// <param name="nodeId">登録するノードID</param>
        /// <param name="createNode">登録時にノードを生成するファクトリ</param>
        /// <param name="buildAction">子ノードを登録する処理</param>
        public NavigationEngineBuilder SetRoot(int nodeId, Func<ISessionNode> createNode, Action<SessionNodeBuilder> buildAction = null) {
            if (createNode == null) {
                throw new ArgumentNullException(nameof(createNode));
            }

            if (_rootSessionBuilder != null) {
                throw new InvalidOperationException("The root session is already set.");
            }

            _rootSessionBuilder = new SessionNodeBuilder(nodeId, createNode() ?? throw new InvalidOperationException("The node factory returned null."), buildAction);
            return this;
        }

        /// <summary>
        /// 遷移経路を解決するRouterを設定する
        /// </summary>
        public NavigationEngineBuilder SetRouter(INavigationRouter router) {
            _router = router;
            return this;
        }

        /// <summary>
        /// 遷移時に親へ接続するノードを登録する
        /// </summary>
        public NavigationEngineBuilder RegisterDynamicNode<TNode>(int nodeId, int? allowedAncestorNodeId = null)
            where TNode : NavNode, new() {
            return RegisterDynamicNode(nodeId, static () => new TNode(), allowedAncestorNodeId);
        }

        /// <summary>
        /// ビルド時にファクトリで生成する動的ノードを登録する
        /// </summary>
        /// <param name="nodeId">登録するノードID</param>
        /// <param name="createNode">ビルド時にノードを生成するファクトリ</param>
        /// <param name="allowedAncestorNodeId">接続先を制限する固定ノードID</param>
        public NavigationEngineBuilder RegisterDynamicNode(int nodeId, Func<NavNode> createNode, int? allowedAncestorNodeId = null) {
            if (createNode == null) {
                throw new ArgumentNullException(nameof(createNode));
            }

            if (nodeId == NavigationEngine.InvalidNodeId || !_dynamicNodes.TryAdd(nodeId, (createNode, allowedAncestorNodeId))) {
                throw new ArgumentException($"Invalid or duplicate dynamic node ID: {nodeId}", nameof(nodeId));
            }

            return this;
        }

#if !USE_VCONTAINER
        /// <summary>
        /// 独自の Session コンテナを構築し、Resolver と所有対象を返すファクトリを設定する
        /// </summary>
        public NavigationEngineBuilder SetSessionContainerFactory(
            Func<IServiceResolver, Action<IServiceRegistry>, (IServiceResolver Resolver, IDisposable Owner)> createContainer) {
            _sessionContainerFactory = createContainer ?? throw new ArgumentNullException(nameof(createContainer));
            return this;
        }
#endif

        /// <summary>
        /// 最上位 Session にコンテナを作る構成でエンジンを生成する
        /// </summary>
        public NavigationEngine Build() => Build(null);

        /// <summary>
        /// 最上位 Session が外部 Resolver を親として使う構成でエンジンを生成する
        /// </summary>
        /// <param name="parentResolver">アプリケーションが所有する親 Resolver。親を指定しない場合は null</param>
#if USE_VCONTAINER
        public NavigationEngine Build(IObjectResolver parentResolver) {
#else
        public NavigationEngine Build(IServiceResolver parentResolver) {
#endif
            if (_rootSessionBuilder == null) {
                throw new InvalidOperationException("The root session is not set. Call SetRoot(...) before Build().");
            }

            if (_built) {
                throw new InvalidOperationException("The builder has already created a navigation system.");
            }

            var nodeMap = new Dictionary<int, INavNode>();
            _rootSessionBuilder.Build(null, nodeMap);
            if (nodeMap.ContainsKey(NavigationEngine.InvalidNodeId)) {
                throw new InvalidOperationException("Node ID 0 is reserved.");
            }

            var dynamicNodes = new Dictionary<int, int?>();
            foreach (var (nodeId, registration) in _dynamicNodes) {
                if (nodeMap.ContainsKey(nodeId) || registration.AllowedAncestorId is int ancestor && !nodeMap.ContainsKey(ancestor)) {
                    throw new InvalidOperationException($"Invalid dynamic node registration: {nodeId}");
                }
            }

            foreach (var (nodeId, registration) in _dynamicNodes) {
                var node = registration.Create() ?? throw new InvalidOperationException($"The node factory for ID {nodeId} returned null.");
                node.SetNavigationParent(nodeId, null);
                nodeMap.Add(nodeId, node);
                dynamicNodes.Add(nodeId, registration.AllowedAncestorId);
            }

#if USE_VCONTAINER
            var system = new NavigationEngine(nodeMap, dynamicNodes, _router, parentResolver);
#else
            var system = new NavigationEngine(nodeMap, dynamicNodes, _router, parentResolver, _sessionContainerFactory);
#endif
            _built = true;
            return system;
        }
    }
}