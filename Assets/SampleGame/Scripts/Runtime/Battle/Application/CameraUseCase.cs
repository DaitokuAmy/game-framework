using UnityEngine;
using VContainer;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトル中の追従カメラ操作を処理する
    /// </summary>
    public sealed class CameraUseCase {
        /// <summary>マウスの移動量を回転角に変換する倍率</summary>
        private const float PointerSensitivity = 0.15f;
        /// <summary>右スティックの水平回転速度（度/秒）</summary>
        private const float StickYawSpeed = 150.0f;
        /// <summary>右スティックの垂直回転速度（度/秒）</summary>
        private const float StickPitchSpeed = 90.0f;

        [Inject]
        private ICameraActorCoordinator _cameraActorCoordinator;

        /// <summary>
        /// 視点操作をカメラの回転量に変換する
        /// </summary>
        /// <param name="input">ポインターの移動量または右スティック入力</param>
        /// <param name="isPointerDelta">入力がフレーム内のポインター移動量ならtrue</param>
        /// <param name="deltaTime">経過時間（秒）</param>
        public void Look(Vector2 input, bool isPointerDelta, float deltaTime) {
            if (input == Vector2.zero || !_cameraActorCoordinator.TryGetCameraViewPort(SessionUseCase.BattleCameraId, out var viewPort)) {
                return;
            }

            var rotation = isPointerDelta
                ? input * PointerSensitivity
                : new Vector2(input.x * StickYawSpeed, input.y * StickPitchSpeed) * deltaTime;
            viewPort.Rotate(rotation);
        }
    }
}
