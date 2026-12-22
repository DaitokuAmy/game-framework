using System.Collections.Generic;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// Router内のノード経路
    /// </summary>
    internal sealed class NavNodeRoute {
        private readonly List<NavNodeRoute> _children = new();

        /// <summary>ノードID</summary>
        public int NodeId { get; }

        /// <summary>親経路</summary>
        public NavNodeRoute Parent { get; }

        /// <summary>子経路一覧</summary>
        public IReadOnlyList<NavNodeRoute> Children => _children;

        /// <summary>ショートカットの有効範囲</summary>
        public NavNodeRoute ShortcutScope { get; set; }

        /// <summary>グローバルショートカットか</summary>
        public bool IsGlobalShortcut { get; set; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="nodeId">ノードID</param>
        /// <param name="parent">親経路</param>
        public NavNodeRoute(int nodeId, NavNodeRoute parent) {
            NodeId = nodeId;
            Parent = parent;
            parent?._children.Add(this);
        }

        /// <summary>
        /// 指定ノードIDに対応する子経路の取得
        /// </summary>
        /// <param name="nodeId">ノードID</param>
        /// <returns>該当する子経路。存在しない場合はnull</returns>
        public NavNodeRoute FindChild(int nodeId) => _children.Find(x => x.NodeId == nodeId);

        /// <summary>
        /// 指定ノードIDに対応する子孫経路を取得
        /// </summary>
        /// <param name="nodeId">ノードID</param>
        /// <returns>該当する子孫経路。存在しない場合はnull</returns>
        public NavNodeRoute FindDescendant(int nodeId) {
            foreach (var child in _children) {
                if (child.NodeId == nodeId) {
                    return child;
                }

                var descendant = child.FindDescendant(nodeId);
                if (descendant != null) {
                    return descendant;
                }
            }

            return null;
        }
    }
}
