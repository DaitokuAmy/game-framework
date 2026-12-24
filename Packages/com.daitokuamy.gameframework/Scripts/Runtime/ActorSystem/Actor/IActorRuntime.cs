using System;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// アクター更新用のインターフェース
    /// </summary>
    internal interface IActorRuntime<TKey> : IDisposable {
        /// <summary>
        /// 初期化処理
        /// </summary>
        /// <param name="id">識別子</param>
        void Initialize(TKey id);
        /// <summary>
        /// 終了処理
        /// </summary>
        void Terminate();
        /// <summary>
        /// プレゼンター更新
        /// </summary>
        /// <param name="deltaTime">経過時間</param>
        void TickPresenter(float deltaTime);
        /// <summary>
        /// ビュー更新
        /// </summary>
        void TickView();
        /// <summary>
        /// ActorBody更新
        /// </summary>
        void TickBody();
        /// <summary>
        /// プレゼンターの後更新
        /// </summary>
        /// <param name="deltaTime">経過時間</param>
        void LateTickPresenter(float deltaTime);
        /// <summary>
        /// ビューの後更新
        /// </summary>
        void LateTickView();
        /// <summary>
        /// ActorBodyの後更新
        /// </summary>
        void LateTickBody();
    }
}
