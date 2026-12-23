using System;
using Unity.Cinemachine;

namespace GameFramework.CameraSystem {
    /// <summary>
    /// カメラを操作するためのComponent
    /// </summary>
    public interface ICameraComponent : IDisposable {
        /// <summary>カメラのアクティブ状態</summary>
        bool IsActive { get; }

        /// <summary>制御対象のCinemachineカメラ</summary>
        ICinemachineCamera BaseCamera { get; }

        /// <summary>
        /// 初期化処理
        /// </summary>
        void Initialize();

        /// <summary>
        /// アクティブ化
        /// </summary>
        void Activate();

        /// <summary>
        /// 非アクティブ化
        /// </summary>
        void Deactivate();

        /// <summary>
        /// 更新処理
        /// </summary>
        /// <param name="deltaTime">変位時間</param>
        void Update(float deltaTime);

        /// <summary>
        /// プライオリティのセット(上書き用)
        /// </summary>
        /// <param name="priority">上書きする優先度</param>
        void SetPriority(int priority);

        /// <summary>
        /// プライオリティのリセット
        /// </summary>
        void ResetPriority();
    }
}
