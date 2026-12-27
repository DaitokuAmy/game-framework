using GameFramework.ActorSystem;
using Sample.Presentation;
using SampleGame.Battle.Application;
using UnityEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// バトルカメラの追従対象を View のターゲットへ反映する
    /// </summary>
    public sealed class CameraActorPresenter : ActorPresenter, ICameraActorViewPort {
        /// <summary>初期位置からの最小ピッチ角</summary>
        private const float MinimumPitch = -28.0f;
        /// <summary>初期位置からの最大ピッチ角</summary>
        private const float MaximumPitch = 45.0f;

        private readonly BattleCameraActorView _view;

        private Camera _camera;
        private Transform _followTarget;
        private float _yaw;
        private float _pitch;
        private float _rollDuration;
        private float _rollElapsed;

        /// <summary>
        /// 追従対象を反映する View を受け取る
        /// </summary>
        /// <param name="view">カメラ Actor の View</param>
        public CameraActorPresenter(BattleCameraActorView view) {
            _view = view;
        }

        /// <inheritdoc/>
        public void SetFollowTarget(Transform target) {
            _followTarget = target;
            _rollDuration = 0.0f;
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
        public void FollowDodgeRoll(float duration) {
            _rollDuration = duration;
            _rollElapsed = 0.0f;
        }

        /// <inheritdoc/>
        public void SetResultShot(bool won, Vector3? destroyedRelay, float progress) {
            if (_followTarget == null) {
                return;
            }

            var t = 1.0f - Mathf.Pow(1.0f - progress, 3.0f);
            var framing = Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(0.22f, 0.58f, progress));
            var center = destroyedRelay ?? _followTarget.position;
            center += Vector3.up * (destroyedRelay.HasValue ? 1.5f : won ? 0.94f : 0.82f);
            var heading = destroyedRelay.HasValue ? _yaw + 180.0f : _followTarget.eulerAngles.y;
            var orbit = won ? Mathf.Lerp(118.0f, 26.0f, t) : Mathf.Lerp(14.0f, 58.0f, t);
            var elevation = won ? Mathf.Lerp(14.0f, -6.0f, t) : Mathf.Lerp(9.0f, 34.0f, t);
            var distance = won ? Mathf.Lerp(4.7f, 3.24f, t) : Mathf.Lerp(2.55f, 4.45f, t);
            var offset = Quaternion.Euler(-elevation, heading + orbit, 0.0f) * Vector3.forward * distance;
            _view.SetShot("Debrief", center, offset, framing * 0.32f);
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() => _followTarget = null;

        /// <inheritdoc/>
        protected override void LateTickInternal(float deltaTime) {
            if (_followTarget == null) {
                return;
            }

            var height = 1.72f;
            if (_rollElapsed < _rollDuration) {
                _rollElapsed = Mathf.Min(_rollElapsed + deltaTime, _rollDuration);
                var weight = Mathf.Sin(Mathf.PI * _rollElapsed / _rollDuration);
                height -= 0.64f * weight * weight;
            }

            _view.SetTargetTransform(_followTarget.position + Vector3.up * height, Quaternion.Euler(_pitch, _yaw, 0.0f));
        }

        /// <inheritdoc/>
        protected override void DeactivateInternal() => _followTarget = null;
    }
}
