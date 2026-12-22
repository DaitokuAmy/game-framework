namespace GameFramework.NavigationSystem {
    /// <summary>
    /// RouterへNavigationSystemの読み取り専用状態を提供するインターフェース
    /// </summary>
    public interface INavigationRouterContext {
        /// <summary>現在のノードID</summary>
        int CurrentNodeId { get; }

        /// <summary>遷移要求を処理中か</summary>
        bool IsTransitioning { get; }

        /// <summary>NavigationSystemが破棄済みか</summary>
        bool IsDisposed { get; }

        /// <summary>
        /// 指定したノードIDが登録されているか確認
        /// </summary>
        /// <param name="nodeId">確認するノードID</param>
        /// <returns>ノードが登録されているか</returns>
        bool ContainsNode(int nodeId);
    }
}
