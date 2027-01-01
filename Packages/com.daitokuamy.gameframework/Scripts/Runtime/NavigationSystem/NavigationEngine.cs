using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// ナビゲーション経路とノードのライフサイクルを管理する
    /// </summary>
    public sealed class NavigationEngine : IDisposable, INavigationRouterContext, IMonitoredStateRouter {
        /// <summary>無効なノードID</summary>
        public const int InvalidNodeId = 0;

        private readonly NavNodeTree _tree;
        private readonly INavigationRouter _router;
        private readonly IReadOnlyDictionary<int, int?> _dynamicNodes;
        private bool _disposed;

        /// <summary>
        /// 開始済みのシーン操作を完了待ちの対象に登録する
        /// </summary>
        internal UnityEngine.AsyncOperation TrackSceneOperation(UnityEngine.AsyncOperation operation) => _tree.TrackSceneOperation(operation);

#if USE_VCONTAINER
        /// <summary>アプリケーションが所有する VContainer Resolver</summary>
        internal IObjectResolver ExternalResolver { get; }
#else
        /// <summary>アプリケーションが所有する外部 Resolver</summary>
        internal IServiceResolver ExternalResolver { get; }
        /// <summary>Session の子コンテナを作成するファクトリ</summary>
        internal Func<IServiceResolver, Action<IServiceRegistry>, (IServiceResolver Resolver, IDisposable Owner)> SessionContainerFactory { get; }
#endif

        /// <summary>現在のノードID</summary>
        public int CurrentNodeId => _tree.Current?.NodeId ?? InvalidNodeId;

        /// <summary>遷移の開始待ちまたは実行中か</summary>
        public bool IsTransitioning => _tree.IsTransitioning;

        int INavigationRouterContext.CurrentNodeId => GetFixedNode()?.NodeId ?? InvalidNodeId;
        bool INavigationRouterContext.IsDisposed => _disposed;

        string IMonitoredStateRouter.Label => _router.GetType().Name;
        string IMonitoredStateRouter.BackStateInfo => GetBackRoute(1) is { IsSuccess: true } route
            ? route.DestinationNodeId.ToString()
            : "None";

        /// <inheritdoc/>
        void IMonitoredStateRouter.GetDetails(List<(string label, string text)> lines) {
            lines.Add(("Current", CurrentNodeId.ToString()));
            var path = GetPath(_tree.Current);
            foreach (var node in path) {
                lines.Add((_dynamicNodes.ContainsKey(node.NodeId) ? "Dynamic" : "Fixed", node.NodeId.ToString()));
            }
        }

        /// <summary>
        /// ノードとルーターを初期化する
        /// </summary>
        internal NavigationEngine(IReadOnlyDictionary<int, INavNode> nodes,
            IReadOnlyDictionary<int, int?> dynamicNodes, INavigationRouter router,
#if USE_VCONTAINER
            IObjectResolver externalResolver) {
            ExternalResolver = externalResolver;
#else
            IServiceResolver externalResolver,
            Func<IServiceResolver, Action<IServiceRegistry>, (IServiceResolver Resolver, IDisposable Owner)> sessionContainerFactory) {
            ExternalResolver = externalResolver;
            SessionContainerFactory = sessionContainerFactory;
#endif
            _tree = new NavNodeTree(nodes, this);
            _dynamicNodes = dynamicNodes;
            _router = router;
            if (router is NavNodeTreeRouter treeRouter) {
                treeRouter.Validate(this);
            }

            if (router is INavigationRouterContextReceiver receiver) {
                receiver.SetContext(this);
            }

            if (router != null) {
                StateMonitor.AddRouter(this);
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            if (_router != null) {
                StateMonitor.RemoveRouter(this);
            }

            _tree.Dispose();
        }

        /// <summary>
        /// 保留中の遷移とノードを更新する
        /// </summary>
        public void Tick() {
            if (!_disposed) {
                _tree.Update();
            }
        }

        /// <summary>
        /// 設定済みのRouterを取得する
        /// </summary>
        public TRouter GetRouter<TRouter>() where TRouter : class, INavigationRouter => _router as TRouter;

        /// <summary>
        /// 指定したノードを取得する
        /// </summary>
        public bool TryGetNode<TNode>(int nodeId, out TNode node) where TNode : class, INavNode {
            node = _tree.TryGetNode(nodeId, out var candidate) ? candidate as TNode : null;
            return node != null;
        }

        /// <inheritdoc/>
        bool INavigationRouterContext.ContainsNode(int nodeId) => IsFixedNodeRegistered(nodeId);

        /// <summary>
        /// 指定されたIDが固定ノードとして登録されているか判定する
        /// </summary>
        internal bool IsFixedNodeRegistered(int nodeId) => !_dynamicNodes.ContainsKey(nodeId) && _tree.TryGetNode(nodeId, out _);

        /// <summary>
        /// 指定した固定または動的ノードへ遷移する
        /// </summary>
        public TransitionHandle<INavNode> TransitionTo(int nodeId, NavigationTransitionOptions options = default,
            ITransition transition = null, ITransitionEffect[] effects = null, CancellationToken ct = default) {
            return TransitionTo<INavNode>(nodeId, null, options, transition, effects, ct);
        }

        /// <summary>
        /// 遷移先を設定してから指定ノードへ遷移する
        /// </summary>
        public TransitionHandle<INavNode> TransitionTo<TNode>(int nodeId, Action<TNode> configure,
            NavigationTransitionOptions options = default, ITransition transition = null, ITransitionEffect[] effects = null,
            CancellationToken ct = default) where TNode : class, INavNode {
            var current = _tree.Current;
            var dynamic = _dynamicNodes.ContainsKey(nodeId);
            if (dynamic && current?.NodeId == nodeId) {
                return Request(NavigationRouteResult.Success(nodeId, NavigationDirection.Forward), null, Configure, options, transition, effects, ct,
                    commitRoute: false);
            }

            var route = dynamic
                ? NavigationRouteResult.Success(current?.NodeId ?? InvalidNodeId, NavigationDirection.Forward)
                : Resolve(nodeId);
            return Request(route, dynamic ? new[] { nodeId } : null, Configure, options, transition, effects, ct, commitRoute: !dynamic);

            void Configure(INavNode node) {
                if (node is not TNode typed) {
                    throw new InvalidOperationException($"Node {nodeId} is not {typeof(TNode).Name}.");
                }

                configure?.Invoke(typed);
            }
        }

        /// <summary>
        /// 固定ノードから親順に動的ノードを接続して遷移する
        /// </summary>
        public TransitionHandle<INavNode> TransitionToPath(int fixedNodeId, IReadOnlyList<int> dynamicNodeIds,
            NavigationTransitionOptions options = default, ITransition transition = null, ITransitionEffect[] effects = null,
            CancellationToken ct = default) {
            return Request(Resolve(fixedNodeId), dynamicNodeIds, null, options, transition, effects, ct, commitRoute: true);
        }

        /// <summary>
        /// 実際に開いた親またはRouterが解決した経路へ戻る
        /// </summary>
        public TransitionHandle<INavNode> Back(int depth = 1, NavigationTransitionOptions options = default,
            ITransition transition = null, ITransitionEffect[] effects = null, CancellationToken ct = default) {
            var route = GetBackRoute(depth);
            return Request(route, null, null, options, transition, effects, ct, commitRoute: depth > GetDynamicDepth());
        }

        /// <summary>
        /// 現在の経路をルートから再構築する
        /// </summary>
        public TransitionHandle<INavNode> Reset(Action<INavNode> configure = null, params ITransitionEffect[] effects) {
            return Request(NavigationRouteResult.Success(CurrentNodeId, NavigationDirection.Forward), null, configure,
                new NavigationTransitionOptions(refresh: true), null, effects, default, commitRoute: false);
        }

        /// <summary>
        /// 指定ノードを先読みし、ハンドルが解放されるまで保持する
        /// </summary>
        public NavNodeWarmUpHandle WarmUp(int nodeId, NavNodeWarmUpLevel level, CancellationToken ct = default) {
            if (_disposed || IsTransitioning || ct.IsCancellationRequested || !Enum.IsDefined(typeof(NavNodeWarmUpLevel), level) ||
                !_tree.TryGetNode(nodeId, out var node)) {
                return FailedWarmUp(nodeId, level, ct);
            }

            INavNode owner = null;
            if (_dynamicNodes.ContainsKey(nodeId)) {
                var path = GetPath(_tree.Current);
                if (path.Count > 0 && path[^1] == node) {
                    path.RemoveAt(path.Count - 1);
                }

                if (path.Count == 0 || !CanAttach(node, path[^1], path)) {
                    return FailedWarmUp(nodeId, level, ct);
                }

                owner = FindWarmUpOwner(path);
            }

            for (var current = node; current != null; current = current == node ? owner ?? node.Parent : current.Parent) {
                if (current is SceneSessionNodeBase && !current.IsActive) {
                    return FailedWarmUp(nodeId, level, ct);
                }
            }

            return _tree.WarmUp(node, owner, level, ct);
        }

        /// <summary>
        /// 先読みの完了を待って保持ハンドルを取得する
        /// </summary>
        public async UniTask<NavNodeWarmUpHandle> WarmUpAsync(int nodeId, NavNodeWarmUpLevel level, CancellationToken ct = default) {
            var handle = WarmUp(nodeId, level, ct);
            await handle;
            return handle;
        }

        /// <summary>
        /// 現在の経路に含まれない動的ノードを親から外す
        /// </summary>
        internal void DetachUnusedDynamicNode(INavNode node) {
            if (_dynamicNodes.ContainsKey(node.NodeId) && !_tree.IsOnCurrentPath(node)) {
                ((NavNode)node).SetNavigationParent(node.NodeId, null);
            }
        }

        /// <summary>
        /// 失敗理由を保持した先読みハンドルを作成する
        /// </summary>
        private static NavNodeWarmUpHandle FailedWarmUp(int nodeId, NavNodeWarmUpLevel level, CancellationToken ct) {
            var handle = new NavNodeWarmUpHandle(nodeId, level, ct, null);
            handle.Fail(ct.IsCancellationRequested
                ? new OperationCanceledException(ct)
                : new InvalidOperationException($"Node {nodeId} cannot be warmed up in the current state."));
            return handle;
        }

        /// <summary>
        /// 指定された固定ノードへの経路を解決する
        /// </summary>
        private NavigationRouteResult Resolve(int nodeId) {
            if (!IsFixedNodeRegistered(nodeId)) {
                return NavigationRouteResult.Failure();
            }

            return _router?.Resolve(GetFixedNode()?.NodeId ?? InvalidNodeId, nodeId)
                   ?? NavigationRouteResult.Success(nodeId, NavigationDirection.Forward);
        }

        /// <summary>
        /// 動的ノードの親とルーターの履歴から戻り先を解決する
        /// </summary>
        private NavigationRouteResult GetBackRoute(int depth) {
            if (depth <= 0) {
                return NavigationRouteResult.Failure();
            }

            var node = _tree.Current;
            while (depth > 0 && node != null && _dynamicNodes.ContainsKey(node.NodeId)) {
                node = node.Parent;
                depth--;
            }

            if (node == null) {
                return NavigationRouteResult.Failure();
            }

            return depth == 0
                ? NavigationRouteResult.Success(node.NodeId, NavigationDirection.Back)
                : _router?.ResolveBack(node.NodeId, depth) ?? NavigationRouteResult.Failure();
        }

        /// <summary>
        /// 現在の経路で最も深い固定ノードを取得する
        /// </summary>
        private INavNode GetFixedNode() {
            var node = _tree.Current;
            while (node != null && _dynamicNodes.ContainsKey(node.NodeId)) {
                node = node.Parent;
            }

            return node;
        }

        /// <summary>
        /// 現在ノードから固定ノードまでに含まれる動的ノードの数を取得する
        /// </summary>
        private int GetDynamicDepth() {
            var depth = 0;
            for (var node = _tree.Current; node != null && _dynamicNodes.ContainsKey(node.NodeId); node = node.Parent) {
                depth++;
            }

            return depth;
        }

        /// <summary>
        /// 経路を検証して動的ノードを接続し、遷移を予約する
        /// </summary>
        private TransitionHandle<INavNode> Request(NavigationRouteResult route, IReadOnlyList<int> dynamicIds, Action<INavNode> configure,
            NavigationTransitionOptions options, ITransition transition, ITransitionEffect[] effects, CancellationToken ct, bool commitRoute) {
            if (_disposed) {
                return new TransitionHandle<INavNode>(new ObjectDisposedException(nameof(NavigationEngine)));
            }

            if (IsTransitioning || ct.IsCancellationRequested) {
                return new TransitionHandle<INavNode>(ct.IsCancellationRequested
                    ? new OperationCanceledException(ct)
                    : new InvalidOperationException("A transition is already pending."));
            }

            if (!route.IsSuccess || !_tree.TryGetNode(route.DestinationNodeId, out var anchor)
                                 || commitRoute && _dynamicNodes.ContainsKey(anchor.NodeId)) {
                return new TransitionHandle<INavNode>(new InvalidOperationException("The navigation route could not be resolved."));
            }

            var path = GetPath(anchor);
            var previousPath = GetPath(_tree.Current);
            var attachedNodes = new List<NavNode>();
            if (dynamicIds != null) {
                foreach (var id in dynamicIds) {
                    var parent = path[^1];
                    if (!TryGetNode<NavNode>(id, out var child) || !CanAttach(child, parent, path)) {
                        return new TransitionHandle<INavNode>(new InvalidOperationException($"Dynamic node {id} cannot be attached to {parent.NodeId}."));
                    }

                    if (((INavNode)child).Parent == null) {
                        attachedNodes.Add(child);
                    }

                    path.Add(child);
                }
            }

            foreach (var node in attachedNodes) {
                var index = path.IndexOf(node);
                node.SetNavigationParent(((INavNode)node).NodeId, path[index - 1]);
            }

            var handle = _tree.TransitionTo(path, options, route.Direction == NavigationDirection.Back, configure, transition,
                effects ?? Array.Empty<ITransitionEffect>(), Complete, ct);
            if (handle.IsDone && handle.Exception != null) {
                Complete(handle.Exception);
            }

            return handle;

            void Complete(Exception error) {
                if (!_disposed) {
                    var releasedPath = error == null ? previousPath : path;
                    for (var i = releasedPath.Count - 1; i >= 0; i--) {
                        var node = releasedPath[i];
                        DetachUnusedDynamicNode(node);
                    }

                    if (_router is ITransactionalNavigationRouter transactional) {
                        if (error == null && commitRoute) {
                            transactional.Commit(route);
                        }
                        else if (error != null) {
                            transactional.Rollback(GetFixedNode()?.NodeId ?? InvalidNodeId);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 親、許可された祖先、先読みの所有者から接続可否を判定する
        /// </summary>
        private bool CanAttach(INavNode child, INavNode parent, List<INavNode> path) {
            return _dynamicNodes.TryGetValue(child.NodeId, out var ancestorId) &&
                   !path.Contains(child) &&
                   (!ancestorId.HasValue || path.Exists(node => node.NodeId == ancestorId.Value)) &&
                   (child.Parent == null || child.Parent == parent) &&
                   (_tree.GetWarmUpOwner(child) is not INavNode owner || owner == FindWarmUpOwner(path));
        }

        /// <summary>
        /// 経路上で最も近い Session を先読みの所有者として取得する
        /// </summary>
        private static INavNode FindWarmUpOwner(List<INavNode> path) {
            return path.FindLast(node => node is ISessionNode);
        }

        /// <summary>
        /// ルートから指定ノードまでの経路を取得する
        /// </summary>
        private static List<INavNode> GetPath(INavNode node) {
            var path = new List<INavNode>();
            while (node != null) {
                path.Add(node);
                node = node.Parent;
            }

            path.Reverse();
            return path;
        }

        /// <summary>
        /// 現在遷移中なNodeの取得
        /// </summary>
        public INavNode GetCurrentNode() {
            return _tree.Current;
        }

        /// <summary>
        /// カレントNodeの親階層に指定のNavNode型が存在するかチェック
        /// </summary>
        public bool CheckNodeTypeInParent<TNode>()
            where TNode : INavNode {
            return _tree.CheckNodeTypeInParent<TNode>();
        }

        /// <summary>
        /// カレントNodeの親階層の中で指定の型のNodeを取得
        /// </summary>
        public TNode GetNodeInParent<TNode>()
            where TNode : INavNode {
            return _tree.GetNodeInParent<TNode>();
        }

        /// <summary>
        /// 指定Nodeの親階層の中で指定の型のNodeを取得
        /// </summary>
        public TNode GetNodeInParent<TNode>(int targetNodeId)
            where TNode : INavNode {
            return _tree.GetNodeInParent<TNode>(targetNodeId);
        }

        /// <summary>
        /// 戻り先のNodeの親階層の中で指定型のNodeを取得
        /// </summary>
        /// <param name="depth">戻る階層</param>
        public TNode GetBackNodeInParent<TNode>(int depth = 1)
            where TNode : INavNode {
            var backKey = GetBackRoute(depth).DestinationNodeId;
            return _tree.GetNodeInParent<TNode>(backKey);
        }

        /// <summary>
        /// 子孫階層の含まれている指定型NodeのNodeIdを取得
        /// </summary>
        public bool TryGetChildNodeId<TNode>(out int nodeId)
            where TNode : INavNode {
            nodeId = InvalidNodeId;

            return _tree.TryGetChildNodeId<TNode>(out nodeId);
        }
    }
}
