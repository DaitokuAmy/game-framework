using System;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Body制御インターフェース
    /// </summary>
    public interface IActorBodyComponent : IDisposable {
        // 実行優先度
        int ExecutionOrder { get; }

        /// <summary>
        /// 初期化処理
        /// </summary>
        /// <param name="body">親Body</param>
        void Initialize(ActorBody body);

        /// <summary>
        /// 更新処理
        /// </summary>
        /// <param name="deltaTime">変位時間</param>
        void Tick(float deltaTime);

        /// <summary>
        /// 後更新処理
        /// </summary>
        /// <param name="deltaTime">変位時間</param>
        void LateTick(float deltaTime);
    }
}
