namespace GameFramework.NavigationSystem {
    /// <summary>
    /// NavigationSystemからRouter Contextを受け取る内部インターフェース
    /// </summary>
    internal interface INavigationRouterContextReceiver {
        /// <summary>
        /// Router Contextを設定
        /// </summary>
        /// <param name="context">NavigationSystemの読み取り専用Context</param>
        void SetContext(INavigationRouterContext context);
    }
}
