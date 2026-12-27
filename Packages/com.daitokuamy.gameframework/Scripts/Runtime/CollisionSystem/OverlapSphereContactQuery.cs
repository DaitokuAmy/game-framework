using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.CollisionSystem {
    /// <summary>
    /// Transformに追従する球の範囲内にあるColliderを観測する
    /// </summary>
    public sealed class OverlapSphereContactQuery : IContactSensorQuery<IReadOnlyList<Collider>> {
        private readonly Transform _originTransform;
        private readonly Vector3 _localOriginOffset;
        private readonly float _radius;
        private readonly LayerMask _layerMask;

        /// <summary>
        /// OverlapSphereの観測条件を設定する
        /// </summary>
        /// <param name="originTransform">原点の基準となるTransform</param>
        /// <param name="localOriginOffset">Transformのローカル座標での球の中心</param>
        /// <param name="radius">ワールド座標での球の半径</param>
        /// <param name="layerMask">検出するレイヤー</param>
        public OverlapSphereContactQuery(Transform originTransform, Vector3 localOriginOffset, float radius, LayerMask layerMask) {
            if (originTransform == null) {
                throw new ArgumentNullException(nameof(originTransform));
            }

            if (!(radius > 0.0f) || float.IsInfinity(radius)) {
                throw new ArgumentOutOfRangeException(nameof(radius));
            }

            _originTransform = originTransform;
            _localOriginOffset = localOriginOffset;
            _radius = radius;
            _layerMask = layerMask;
        }

        /// <inheritdoc/>
        public ContactObservation<IReadOnlyList<Collider>> Observe() {
            var origin = _originTransform.TransformPoint(_localOriginOffset);
            var colliders = Physics.OverlapSphere(origin, _radius, _layerMask, QueryTriggerInteraction.Ignore);
            if (colliders.Length == 0) {
                return ContactObservation<IReadOnlyList<Collider>>.NoDetection;
            }

            return ContactObservation<IReadOnlyList<Collider>>.Detected(Array.AsReadOnly(colliders));
        }
    }
}
