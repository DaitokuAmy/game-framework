namespace GameFramework.NavigationSystem {
    /// <summary>
    /// ナビゲーション経路を解決するインターフェース
    /// </summary>
    public interface INavigationRouter {
        /// <summary>
        /// 遷移先への経路を解決する
        /// </summary>
        /// <param name="currentNodeId">現在のノードID</param>
        /// <param name="destinationNodeId">遷移先のノードID</param>
        /// <returns>経路の解決結果</returns>
        NavigationRouteResult Resolve(int currentNodeId, int destinationNodeId);

        /// <summary>
        /// 現在位置から親方向への経路を解決する
        /// </summary>
        /// <param name="currentNodeId">現在のノードID</param>
        /// <param name="depth">親方向へ戻る階層数</param>
        /// <returns>経路の解決結果</returns>
        NavigationRouteResult ResolveBack(int currentNodeId, int depth = 1);
    }
}
