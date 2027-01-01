namespace GameFramework.NavigationSystem {
    /// <summary>
    /// Session のサービス準備完了を受け取るコンポーネント
    /// </summary>
    public interface IServiceInjected {
        /// <summary>
        /// Session のサービス登録とコンテナの構築が完了した後、Standby の前に呼び出される
        /// </summary>
        /// <remarks>VContainer を使用する構成では、この通知の前に依存が注入される</remarks>
        void OnServiceInjected();
    }
}
