namespace GameFramework.ActorSystem {
    /// <summary>
    /// アクター見た目管理用のインターフェース
    /// </summary>
    public interface IActorView : IActorLifecycle {
        /// <summary>
        /// Actorが保持するActorBodyをViewに関連付ける
        /// </summary>
        /// <param name="body">Viewが使用するActorBody</param>
        void Attach(ActorBody body);

        /// <summary>
        /// ViewからActorBodyへの関連付けを解除する
        /// </summary>
        void Detach();

        /// <summary>
        /// 更新処理
        /// </summary>
        void Tick();

        /// <summary>
        /// 後更新処理
        /// </summary>
        void LateTick();
    }
}
