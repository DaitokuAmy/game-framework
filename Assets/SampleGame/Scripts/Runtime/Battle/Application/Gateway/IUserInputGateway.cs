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
        /// ポーズ中は戻る操作を受け付けながら、戦闘の操作を停止する
        /// </summary>
        /// <param name="paused">戦闘の操作を停止するか</param>
        void SetGameplayPaused(bool paused);

        /// <summary>
        /// デバッグメニューの表示に合わせて戦闘入力とカーソルを切り替える
        /// </summary>
        /// <param name="visible">デバッグメニューを表示しているか</param>
        void SetDebugMenuVisible(bool visible);

        /// <summary>
        /// 入力の受付を維持したままカーソルを表示してロックを解除する
        /// </summary>
        void ReleaseCursor();

        /// <summary>
        /// 入力を無効にする
        /// </summary>
        void Disable();
    }
}
