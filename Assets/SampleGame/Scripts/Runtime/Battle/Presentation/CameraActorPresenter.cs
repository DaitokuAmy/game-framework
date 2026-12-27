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

        /// <summary>
        /// 追従対象を反映する View を受け取る
        /// </summary>
        /// <param name="view">カメラ Actor の View</param>
        public CameraActorPresenter(CameraActorView view) {
            _view = view;
        }

        /// <inheritdoc/>
        public void SetFollowTarget(Transform target) => _followTarget = target;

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

            _followTarget.GetPositionAndRotation(out var position, out var rotation);
            _view.SetTargetTransform(position, rotation);
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() => _followTarget = null;
    }
}
