using System;
using System.Collections.Generic;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// NavNodeTreeRouterの構成を定義するBuilder
    /// </summary>
    public sealed class NavNodeTreeRouterBuilder {
        private readonly List<NavNodeTreeRouterNodeBuilder> _roots = new();

        /// <summary>
        /// コンストラクタ
        /// </summary>
        private NavNodeTreeRouterBuilder() {
        }

        /// <summary>
        /// Builderの生成
        /// </summary>
        /// <returns>生成したBuilder</returns>
        public static NavNodeTreeRouterBuilder Create() => new();

        /// <summary>
        /// 最上位ノードの追加
        /// </summary>
        /// <param name="nodeId">追加するノードID</param>
        /// <param name="buildAction">追加したノードの構築処理</param>
        /// <returns>このBuilder</returns>
        public NavNodeTreeRouterBuilder AddRoot(int nodeId, Action<NavNodeTreeRouterNodeBuilder> buildAction = null) {
            var builder = Add(nodeId, null);
            _roots.Add(builder);
            buildAction?.Invoke(builder);
            return this;
        }

        /// <summary>
        /// Routerの構築
        /// </summary>
        /// <returns>構築したRouter</returns>
        public NavNodeTreeRouter Build() {
            var roots = new List<NavNodeRoute>();
            var builderRoutes = new Dictionary<NavNodeTreeRouterNodeBuilder, NavNodeRoute>();
            foreach (var builder in _roots) {
                roots.Add(BuildRoute(builder, null, builderRoutes));
            }

            var globalShortcuts = new Dictionary<int, NavNodeRoute>();
            var scopedShortcuts = new Dictionary<NavNodeRoute, Dictionary<int, NavNodeRoute>>();
            foreach (var pair in builderRoutes) {
                var builder = pair.Key;
                var route = pair.Value;
                if (builder.IsGlobalShortcut) {
                    if (!globalShortcuts.TryAdd(route.NodeId, route)) {
                        throw new InvalidOperationException($"Global shortcut destination is duplicated. Node ID: {route.NodeId}");
                    }

                    route.IsGlobalShortcut = true;
                }

                var scope = ResolveShortcutScope(builder, builderRoutes);
                if (scope == null) {
                    continue;
                }

                if (!scopedShortcuts.TryGetValue(scope, out var shortcuts)) {
                    shortcuts = new Dictionary<int, NavNodeRoute>();
                    scopedShortcuts.Add(scope, shortcuts);
                }

                if (!shortcuts.TryAdd(route.NodeId, route)) {
                    throw new InvalidOperationException($"Scoped shortcut destination is duplicated. Node ID: {route.NodeId}");
                }

                route.ShortcutScope = scope;
            }

            return new NavNodeTreeRouter(roots, globalShortcuts, scopedShortcuts);
        }

        /// <summary>
        /// Routerノードの追加
        /// </summary>
        /// <param name="nodeId">追加するノードID</param>
        /// <param name="parent">親ノードのBuilder</param>
        /// <returns>追加したノードのBuilder</returns>
        internal NavNodeTreeRouterNodeBuilder Add(int nodeId, NavNodeTreeRouterNodeBuilder parent) {
            if (nodeId == 0) {
                throw new ArgumentOutOfRangeException(nameof(nodeId));
            }

            var siblings = parent == null ? _roots : parent.Children;
            foreach (var sibling in siblings) {
                if (sibling.NodeId == nodeId) {
                    throw new InvalidOperationException($"Router node ID is duplicated under the same parent. Node ID: {nodeId}");
                }
            }

            return new NavNodeTreeRouterNodeBuilder(this, nodeId, parent);
        }

        /// <summary>
        /// Routerノードから経路を構築
        /// </summary>
        /// <param name="builder">構築対象のノードBuilder</param>
        /// <param name="parent">親経路</param>
        /// <param name="builderRoutes">Builderと経路の対応表</param>
        /// <returns>構築した経路</returns>
        private NavNodeRoute BuildRoute(NavNodeTreeRouterNodeBuilder builder, NavNodeRoute parent,
            Dictionary<NavNodeTreeRouterNodeBuilder, NavNodeRoute> builderRoutes) {
            var route = new NavNodeRoute(builder.NodeId, parent);
            builderRoutes.Add(builder, route);
            foreach (var child in builder.Children) {
                BuildRoute(child, route, builderRoutes);
            }

            return route;
        }

        /// <summary>
        /// ショートカットの有効範囲を解決
        /// </summary>
        /// <param name="builder">ショートカット対象のBuilder</param>
        /// <param name="builderRoutes">Builderと経路の対応表</param>
        /// <returns>有効範囲となる経路。未設定の場合はnull</returns>
        private NavNodeRoute ResolveShortcutScope(NavNodeTreeRouterNodeBuilder builder,
            Dictionary<NavNodeTreeRouterNodeBuilder, NavNodeRoute> builderRoutes) {
            if (builder.ShortcutScope != null) {
                if (!builderRoutes.TryGetValue(builder.ShortcutScope, out var explicitScope)) {
                    throw new InvalidOperationException("Shortcut scope does not belong to this Router.");
                }

                return explicitScope;
            }

            if (!builder.ShortcutScopeNodeId.HasValue) {
                return null;
            }

            NavNodeTreeRouterNodeBuilder matched = null;
            foreach (var candidate in builderRoutes.Keys) {
                if (candidate.NodeId != builder.ShortcutScopeNodeId.Value) {
                    continue;
                }

                if (matched != null) {
                    throw new InvalidOperationException(
                        $"Shortcut scope node ID is ambiguous. Use the Builder overload. Node ID: {builder.ShortcutScopeNodeId.Value}");
                }

                matched = candidate;
            }

            if (matched == null) {
                throw new InvalidOperationException($"Shortcut scope was not found. Node ID: {builder.ShortcutScopeNodeId.Value}");
            }

            return builderRoutes[matched];
        }
    }
}
