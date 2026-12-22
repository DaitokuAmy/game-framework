using System;
using System.Collections.Generic;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// Routerノードの接続を定義するBuilder
    /// </summary>
    public sealed class NavNodeTreeRouterNodeBuilder {
        private readonly NavNodeTreeRouterBuilder _owner;
        private readonly int _nodeId;
        private readonly NavNodeTreeRouterNodeBuilder _parent;
        private readonly List<NavNodeTreeRouterNodeBuilder> _children = new();

        private NavNodeTreeRouterNodeBuilder _shortcutScope;
        private int? _shortcutScopeNodeId;
        private bool _globalShortcut;

        /// <summary>親ノードのBuilder</summary>
        internal NavNodeTreeRouterNodeBuilder Parent => _parent;

        /// <summary>ノードID</summary>
        internal int NodeId => _nodeId;

        /// <summary>子ノードのBuilder一覧</summary>
        internal IReadOnlyList<NavNodeTreeRouterNodeBuilder> Children => _children;

        /// <summary>ショートカットの有効範囲となるBuilder</summary>
        internal NavNodeTreeRouterNodeBuilder ShortcutScope => _shortcutScope;

        /// <summary>ショートカットの有効範囲となるノードID</summary>
        internal int? ShortcutScopeNodeId => _shortcutScopeNodeId;

        /// <summary>グローバルショートカットか</summary>
        internal bool IsGlobalShortcut => _globalShortcut;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="owner">所有するRouter Builder</param>
        /// <param name="nodeId">ノードID</param>
        /// <param name="parent">親ノードのBuilder</param>
        internal NavNodeTreeRouterNodeBuilder(NavNodeTreeRouterBuilder owner, int nodeId, NavNodeTreeRouterNodeBuilder parent) {
            _owner = owner;
            _nodeId = nodeId;
            _parent = parent;
        }

        /// <summary>
        /// 子ノードの接続
        /// </summary>
        /// <param name="nodeId">接続する子ノードID</param>
        /// <param name="buildAction">子ノードの構築処理</param>
        /// <returns>このBuilder</returns>
        public NavNodeTreeRouterNodeBuilder Connect(int nodeId, Action<NavNodeTreeRouterNodeBuilder> buildAction = null) {
            var child = _owner.Add(nodeId, this);
            _children.Add(child);
            buildAction?.Invoke(child);
            return this;
        }

        /// <summary>
        /// ショートカットの有効範囲を設定
        /// </summary>
        /// <param name="baseNodeId">有効範囲の起点ノードID</param>
        /// <returns>このBuilder</returns>
        public NavNodeTreeRouterNodeBuilder SetShortcutScope(int baseNodeId) {
            _shortcutScopeNodeId = baseNodeId;
            _shortcutScope = null;
            return this;
        }

        /// <summary>
        /// ショートカットの有効範囲を設定
        /// </summary>
        /// <param name="baseNodeBuilder">有効範囲の起点ノードBuilder</param>
        /// <returns>このBuilder</returns>
        public NavNodeTreeRouterNodeBuilder SetShortcutScope(NavNodeTreeRouterNodeBuilder baseNodeBuilder) {
            if (baseNodeBuilder == null) {
                throw new ArgumentNullException(nameof(baseNodeBuilder));
            }

            _shortcutScope = baseNodeBuilder;
            _shortcutScopeNodeId = null;
            return this;
        }

        /// <summary>
        /// グローバルショートカットとして設定
        /// </summary>
        /// <returns>このBuilder</returns>
        public NavNodeTreeRouterNodeBuilder SetGlobalShortcut() {
            _globalShortcut = true;
            return this;
        }
    }
}
