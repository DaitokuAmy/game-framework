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

        /// <summary>
        /// Domain が確定した空中状態を反映する
        /// </summary>
        /// <param name="isAirborne">空中にいる場合はtrue</param>
        void SetAirborne(bool isAirborne);
    }
}
