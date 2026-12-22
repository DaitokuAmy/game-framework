namespace GameFramework.NavigationSystem {
    /// <summary>
    /// ナビゲーション遷移の実行設定
    /// </summary>
    public readonly struct NavigationTransitionOptions {
        /// <summary>遷移先を再構築するか</summary>
        public bool Refresh { get; }

        /// <summary>再構築の起点となるノードID</summary>
        public int? RefreshBaseNodeId { get; }

        /// <summary>遷移を即時実行するか</summary>
        public bool Immediate { get; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="refresh">経路を再構築するか</param>
        /// <param name="refreshBaseNodeId">再構築を開始するノードID</param>
        /// <param name="immediate">遷移を即時実行するか</param>
        public NavigationTransitionOptions(bool refresh = false, int? refreshBaseNodeId = null, bool immediate = false) {
            Refresh = refresh;
            RefreshBaseNodeId = refreshBaseNodeId;
            Immediate = immediate;
        }
    }
}
