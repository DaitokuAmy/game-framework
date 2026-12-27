namespace SampleGame.Battle.Application {
    /// <summary>
    /// Battle のユーザー入力の受付を制御する
    /// </summary>
    public interface IUserInputGateway {
        /// <summary>
        /// 入力を有効にする
        /// </summary>
        void Enable();

        /// <summary>
        /// 入力を無効にする
        /// </summary>
        void Disable();
    }
}
