namespace GameFramework.ActorSystem {
    /// <summary>
    /// アクションを再生していない間の表示状態
    /// </summary>
    public interface IBaseState {
        /// <summary>
        /// 表示を開始する
        /// </summary>
        void Enter();

        /// <summary>
        /// 表示を更新する
        /// </summary>
        /// <param name="deltaTime">表示の経過時間</param>
        void Tick(float deltaTime);

        /// <summary>
        /// 表示を終了する
        /// </summary>
        void Exit();
    }
}
