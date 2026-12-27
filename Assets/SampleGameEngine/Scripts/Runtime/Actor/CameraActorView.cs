using GameFramework.ActorSystem;
using GameFramework.CameraSystem;
using Unity.Cinemachine;
using UnityEngine;

namespace Sample.Presentation {
    /// <summary>
    /// カメラ制御用アクタービュー
    /// </summary>
    public class CameraActorView : ActorView {
        private Transform _targetPoint;

        /// <summary>このViewが使用するCinemachineのBodyコンポーネント</summary>
        public CinemachineBodyComponent CameraBody => Body.GetBodyComponent<CinemachineBodyComponent>();

        /// <inheritdoc/>
        protected override void AttachInternal() {
            base.AttachInternal();
            _targetPoint = Body.Locators["TargetPoint"];
        }

        /// <inheritdoc/>
        protected override void DetachInternal() {
            _targetPoint = null;
            base.DetachInternal();
        }

        /// <summary>
        /// ターゲットのTransform情報を設定
        /// </summary>
        /// <param name="position">ターゲットのワールド座標</param>
        /// <param name="rotation">ターゲットのワールド回転</param>
        public void SetTargetTransform(Vector3 position, Quaternion rotation) {
            _targetPoint.position = position;
            _targetPoint.rotation = rotation;
        }

        /// <summary>
        /// 遮蔽物の手前に仮想カメラを置き、被写体を画面内の指定位置に収める
        /// </summary>
        /// <param name="key">追従処理を持たない仮想カメラの登録キー</param>
        /// <param name="focus">被写体の中心</param>
        /// <param name="offset">中心からのカメラ位置</param>
        /// <param name="framing">被写体を右へ寄せる比率（画面半幅を 1 とする）</param>
        public void SetShot(string key, Vector3 focus, Vector3 offset, float framing) {
            if (!CameraBody.TryGetCameraComponent<ICameraComponent>(key, out var component) || component.BaseCamera is not CinemachineCamera camera) {
                return;
            }

            var axis = offset.normalized;
            float distance = offset.magnitude;
            if (Physics.SphereCast(focus, 0.16f, axis, out var hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) {
                distance = Mathf.Max(0.32f, hit.distance - 0.05f);
            }

            var rotation = Quaternion.LookRotation(-axis);
            float halfWidth = Mathf.Tan(camera.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad) * CameraBody.OutputCamera.aspect;
            float yaw = -Mathf.Atan(halfWidth * framing) * Mathf.Rad2Deg;
            camera.transform.SetPositionAndRotation(focus + axis * distance, rotation * Quaternion.Euler(0.0f, yaw, 0.0f));
            if (CameraBody.RequestedCameraKey != key) {
                CameraBody.TrySwitchTo(key, new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0.0f));
            }
        }
    }
}
