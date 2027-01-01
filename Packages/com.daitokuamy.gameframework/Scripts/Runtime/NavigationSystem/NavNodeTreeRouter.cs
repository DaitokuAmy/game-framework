using System;
using System.Collections.Generic;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// 画面遷移図からナビゲーション経路を解決するRouter
    /// </summary>
    public sealed class NavNodeTreeRouter : INavigationRouter, ITransactionalNavigationRouter {
        private readonly IReadOnlyList<NavNodeRoute> _roots;
        private readonly IReadOnlyDictionary<int, NavNodeRoute> _globalShortcuts;
        private readonly IReadOnlyDictionary<NavNodeRoute, Dictionary<int, NavNodeRoute>> _scopedShortcuts;

        private NavNodeRoute _currentRoute;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="roots">最上位経路一覧</param>
        /// <param name="globalShortcuts">グローバルショートカット</param>
        /// <param name="scopedShortcuts">経路ごとのショートカット</param>
        internal NavNodeTreeRouter(IReadOnlyList<NavNodeRoute> roots, IReadOnlyDictionary<int, NavNodeRoute> globalShortcuts,
            IReadOnlyDictionary<NavNodeRoute, Dictionary<int, NavNodeRoute>> scopedShortcuts) {
            _roots = roots;
            _globalShortcuts = globalShortcuts;
            _scopedShortcuts = scopedShortcuts;
        }

        /// <inheritdoc/>
        public NavigationRouteResult Resolve(int currentNodeId, int destinationNodeId) {
            if (_currentRoute == null) {
                return ResolveInitial(destinationNodeId);
            }

            if (_currentRoute.NodeId != currentNodeId) {
                return NavigationRouteResult.Failure();
            }

            for (var ancestor = _currentRoute.Parent; ancestor != null; ancestor = ancestor.Parent) {
                if (ancestor.NodeId == destinationNodeId) {
                    return new NavigationRouteResult(
                        ancestor.NodeId,
                        NavigationDirection.Back,
                        ancestor);
                }
            }

            var child = _currentRoute.FindChild(destinationNodeId);
            if (child != null) {
                return new NavigationRouteResult(child.NodeId, NavigationDirection.Forward, child, child == _currentRoute);
            }

            for (var scope = _currentRoute; scope != null; scope = scope.Parent) {
                if (_scopedShortcuts.TryGetValue(scope, out var shortcuts)
                    && shortcuts.TryGetValue(destinationNodeId, out var shortcut)) {
                    return new NavigationRouteResult(shortcut.NodeId, NavigationDirection.Forward, shortcut,
                        shortcut == _currentRoute);
                }
            }

            if (_globalShortcuts.TryGetValue(destinationNodeId, out var global)) {
                return new NavigationRouteResult(global.NodeId, NavigationDirection.Forward, global,
                    global == _currentRoute);
            }

            // 同一Session配下では、現在のScreenから兄弟Screenや子Session内のScreenへ直接遷移できる。
            // 履歴には中間のSessionを積まず、呼び出し元の表示位置をそのまま残す。
            var siblingScope = _currentRoute.Parent;
            for (var scope = siblingScope; scope != null; scope = scope.Parent) {
                if (scope.ShortcutScope == null) {
                    continue;
                }

                siblingScope = scope;
                break;
            }

            var siblingOrNested = siblingScope?.FindDescendant(destinationNodeId);
            if (siblingOrNested != null && siblingOrNested != _currentRoute) {
                return new NavigationRouteResult(
                    siblingOrNested.NodeId,
                    NavigationDirection.Forward,
                    siblingOrNested);
            }

            return destinationNodeId == _currentRoute.NodeId
                ? new NavigationRouteResult(_currentRoute.NodeId, NavigationDirection.Forward, _currentRoute, true)
                : NavigationRouteResult.Failure();
        }

        /// <inheritdoc/>
        public NavigationRouteResult ResolveBack(int currentNodeId, int depth = 1) {
            if (depth <= 0 || _currentRoute == null || _currentRoute.NodeId != currentNodeId) {
                return NavigationRouteResult.Failure();
            }

            var destination = _currentRoute;
            for (var i = 0; i < depth && destination.Parent != null; i++) {
                destination = destination.Parent;
            }

            return destination == _currentRoute
                ? NavigationRouteResult.Failure()
                : new NavigationRouteResult(destination.NodeId, NavigationDirection.Back, destination);
        }

        /// <inheritdoc/>
        void ITransactionalNavigationRouter.Commit(NavigationRouteResult route) {
            if (route.GetTransaction() is NavNodeRoute destination) {
                _currentRoute = destination;
            }
        }

        /// <inheritdoc/>
        void ITransactionalNavigationRouter.Rollback(int currentNodeId) {
            if (currentNodeId == 0) {
                _currentRoute = null;
                return;
            }

            for (var route = _currentRoute; route != null; route = route.Parent) {
                if (route.NodeId == currentNodeId) {
                    _currentRoute = route;
                    return;
                }
            }

            _currentRoute = null;
        }

        /// <summary>
        /// 経路図に含まれるNode IDがNavigation Nodeツリーに存在することを検証
        /// </summary>
        /// <param name="system">検証対象のNavigation Nodeツリー</param>
        internal void Validate(NavigationEngine system) {
            foreach (var root in _roots) {
                ValidateRoute(root, system);
            }
        }

        /// <summary>
        /// 初期経路を解決
        /// </summary>
        /// <param name="destinationNodeId">遷移先のノードID</param>
        /// <returns>経路の解決結果</returns>
        private NavigationRouteResult ResolveInitial(int destinationNodeId) {
            var rootFound = new List<NavNodeRoute>();
            foreach (var root in _roots) {
                if (root.NodeId == destinationNodeId) {
                    rootFound.Add(root);
                }
            }

            if (rootFound.Count > 0) {
                return rootFound.Count == 1
                    ? new NavigationRouteResult(rootFound[0].NodeId, NavigationDirection.Forward, rootFound[0])
                    : NavigationRouteResult.Failure();
            }

            var found = new List<NavNodeRoute>();
            foreach (var root in _roots) {
                foreach (var child in root.Children) {
                    FindRoutes(child, destinationNodeId, found);
                }
            }

            return found.Count == 1
                ? new NavigationRouteResult(found[0].NodeId, NavigationDirection.Forward, found[0])
                : NavigationRouteResult.Failure();
        }

        /// <summary>
        /// 指定Node IDと一致する経路を収集
        /// </summary>
        /// <param name="route">探索する経路</param>
        /// <param name="destinationNodeId">遷移先のNode ID</param>
        /// <param name="found">一致した経路一覧</param>
        private void FindRoutes(NavNodeRoute route, int destinationNodeId, List<NavNodeRoute> found) {
            if (route.NodeId == destinationNodeId) {
                found.Add(route);
            }

            foreach (var child in route.Children) {
                FindRoutes(child, destinationNodeId, found);
            }
        }

        /// <summary>
        /// 経路と子経路のNode IDを検証
        /// </summary>
        /// <param name="route">検証する経路</param>
        /// <param name="system">Navigation Nodeツリー</param>
        private void ValidateRoute(NavNodeRoute route, NavigationEngine system) {
            if (!system.IsFixedNodeRegistered(route.NodeId)) {
                throw new InvalidOperationException(
                    $"Navigation route references an unregistered node. Node ID: {route.NodeId}");
            }

            foreach (var child in route.Children) {
                ValidateRoute(child, system);
            }
        }
    }
}
