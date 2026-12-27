namespace SampleGame.Battle.Application {
    /// <summary>
    /// プレイヤー Actor の表示状態を更新するポート
    /// </summary>
    public interface IPlayerActorViewModelPort {
        /// <summary>
        /// プレイヤーの Body を有効または無効にする
        /// </summary>
        /// <param name="active">Bodyを有効にする場合はtrue</param>
        void SetBodyActive(bool active);
    }
}
