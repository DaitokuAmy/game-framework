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
        private readonly CameraActorView _view;

        private Transform _followTarget;
        private Quaternion _followRotation;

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
                _followRotation = target.rotation;
            }
        }

        /// <inheritdoc/>
        public Vector3 GetForward() => _view.CameraBody.OutputCamera.transform.forward;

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

            _view.SetTargetTransform(_followTarget.position, _followRotation);
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() => _followTarget = null;
    }
}
