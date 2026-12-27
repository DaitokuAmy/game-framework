using System;
using UnityEngine;

namespace GameFramework.CollisionSystem {
    /// <summary>
    /// Transformに追従するSphereCastで表面を観測する
    /// </summary>
    public sealed class SphereCastContactQuery : IContactSensorQuery<SurfaceHit> {
        private readonly Transform _originTransform;
        private readonly Vector3 _localOriginOffset;
        private readonly Vector3 _localDirection;
        private readonly float _radius;
        private readonly float _distance;
        private readonly LayerMask _layerMask;

        /// <summary>
        /// SphereCastの観測条件を設定する
        /// </summary>
        /// <param name="originTransform">原点と方向の基準となるTransform</param>
        /// <param name="localOriginOffset">Transformのローカル座標での原点</param>
        /// <param name="localDirection">Transformのローカル座標での方向</param>
        /// <param name="radius">ワールド座標での球の半径</param>
        /// <param name="distance">ワールド座標での最大移動距離</param>
        /// <param name="layerMask">検出するレイヤー</param>
        public SphereCastContactQuery(Transform originTransform, Vector3 localOriginOffset, Vector3 localDirection, float radius, float distance, LayerMask layerMask) {
            if (originTransform == null) {
                throw new ArgumentNullException(nameof(originTransform));
            }

            var direction = localDirection.normalized;
            if (direction == Vector3.zero) {
                throw new ArgumentException("Cast direction must be nonzero.", nameof(localDirection));
            }

            if (!(radius > 0.0f) || float.IsInfinity(radius)) {
                throw new ArgumentOutOfRangeException(nameof(radius));
            }

            if (!(distance > 0.0f)) {
                throw new ArgumentOutOfRangeException(nameof(distance));
            }

            _originTransform = originTransform;
            _localOriginOffset = localOriginOffset;
            _localDirection = direction;
            _radius = radius;
            _distance = distance;
            _layerMask = layerMask;
        }

        /// <inheritdoc/>
        public ContactObservation<SurfaceHit> Observe() {
            var origin = _originTransform.TransformPoint(_localOriginOffset);
            var direction = _originTransform.TransformDirection(_localDirection);
            if (Physics.SphereCast(origin, _radius, direction, out var hit, _distance, _layerMask, QueryTriggerInteraction.Ignore)) {
                return ContactObservation<SurfaceHit>.Detected(new SurfaceHit(hit.point, hit.normal, hit.distance));
            }

            return ContactObservation<SurfaceHit>.NoDetection;
        }
    }
}
