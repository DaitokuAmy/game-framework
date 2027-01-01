using System;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// ActorのPresenterとViewに共通するライフサイクル
    /// </summary>
    public interface IActorLifecycle : IDisposable {
        /// <summary>
        /// 有効状態になった際の処理
        /// </summary>
        void Activate();

        /// <summary>
        /// 無効状態になった際の処理
        /// </summary>
        void Deactivate();
    }
}
