namespace GameFramework.NavigationSystem {
    /// <summary>
    /// 遷移成功後にRouter状態を確定する内部インターフェース
    /// </summary>
    internal interface ITransactionalNavigationRouter {
        /// <summary>
        /// 解決済み経路を現在位置として確定
        /// </summary>
        /// <param name="route">確定する経路解決結果</param>
        void Commit(NavigationRouteResult route);

        /// <summary>
        /// 遷移失敗後のNavigationSystemの現在位置へRouter状態を復元
        /// </summary>
        /// <param name="currentNodeId">復元後の現在ノードID</param>
        void Rollback(int currentNodeId);
    }
}
