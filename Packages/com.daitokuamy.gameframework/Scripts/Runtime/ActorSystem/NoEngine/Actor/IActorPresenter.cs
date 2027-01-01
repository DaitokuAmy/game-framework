namespace GameFramework.ActorSystem {
    /// <summary>
    /// アクター見た目反映用のインターフェース
    /// </summary>
    public interface IActorPresenter : IActorLifecycle {
        /// <summary>
        /// 更新処理
        /// </summary>
        /// <param name="deltaTime">経過時間</param>
        void Tick(float deltaTime);

        /// <summary>
        /// 後更新処理
        /// </summary>
        /// <param name="deltaTime">経過時間</param>
        void LateTick(float deltaTime);
    }
}
