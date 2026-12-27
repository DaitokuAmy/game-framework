using System;
using GameFramework.ActorSystem;
using Sample.Presentation;
using SampleGame.Battle.Application;
using UnityEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// バトルカメラの追従対象を View のターゲットへ反映する
    /// </summary>
    public sealed class CameraActorPresenter : ICameraActorViewPort, IActorPresenter {
        /// <summary>初期位置からの最小ピッチ角</summary>
        private const float MinimumPitch = -28.0f;
        /// <summary>初期位置からの最大ピッチ角</summary>
        private const float MaximumPitch = 45.0f;

        private readonly CameraActorView _view;

        private Camera _camera;
        private Transform _followTarget;
        private float _yaw;
        private float _pitch;

        /// <summary>
        /// 追従対象を反映する View を受け取る
        /// </summary>
        /// <param name="view">カメラ Actor の View</param>
        public CameraActorPresenter(CameraActorView view) {
            _view = view;
        }

        /// <inheritdoc/>
        public void SetFollowTarget(Transform target) {
            _followTarget = target;
            if (target != null) {
                _yaw = target.eulerAngles.y;
                _pitch = 0.0f;
            }
        }

        /// <inheritdoc/>
        public Vector3 GetForward() => Quaternion.Euler(0.0f, _yaw, 0.0f) * Vector3.forward;

        /// <inheritdoc/>
        public Ray GetAimRay() {
            if (_camera == null) {
                _camera = _view.Transform.GetComponentInChildren<Camera>(true);
            }

            return _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0.0f));
        }

        /// <inheritdoc/>
        public void Rotate(Vector2 rotation) {
            _yaw = Mathf.Repeat(_yaw + rotation.x, 360.0f);
            _pitch = Mathf.Clamp(_pitch - rotation.y, MinimumPitch, MaximumPitch);
        }

        /// <inheritdoc/>
        void IActorLifecycle.Activate() {
        }

        /// <inheritdoc/>
        void IActorLifecycle.Deactivate() => _followTarget = null;

        /// <inheritdoc/>
        void IActorPresenter.Tick(float deltaTime) {
        }

        /// <inheritdoc/>
        void IActorPresenter.LateTick(float deltaTime) {
            if (_followTarget == null) {
                _followTarget = null;
                return;
            }

            _view.SetTargetTransform(_followTarget.position + Vector3.up * 1.72f, Quaternion.Euler(_pitch, _yaw, 0.0f));
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() => _followTarget = null;
    }
}
