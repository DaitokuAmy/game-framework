namespace SampleGame.Battle.Application {
    /// <summary>
    /// 中継機 Actor の表示を更新する
    /// </summary>
    public interface IRelayActorViewPort {
        /// <summary>
        /// 耐久表示と信号を更新する
        /// </summary>
        /// <param name="integrity">中継機の残り耐久率</param>
        void Present(int integrity);

        /// <summary>
        /// 破壊された中継機を表示する
        /// </summary>
        /// <param name="progress">演出の進行率</param>
        void ShowWreck(float progress);
    }
}
