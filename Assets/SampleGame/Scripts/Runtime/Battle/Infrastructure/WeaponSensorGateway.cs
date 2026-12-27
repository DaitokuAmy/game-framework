using SampleGame.Battle.Application;
using UnityEngine;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// 射手自身とトリガーを除外してステージの遮蔽物を検出する
    /// </summary>
    public sealed class WeaponSensorGateway : IWeaponSensorGateway {
        private readonly RaycastHit[] _hits = new RaycastHit[32];

        /// <inheritdoc/>
        public float MeasureRange(Ray aim, Transform owner) {
            float nearest = 80.0f;
            int count = Physics.RaycastNonAlloc(aim, _hits, nearest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) {
                var hit = _hits[i];
                if (hit.distance < nearest && !hit.collider.transform.IsChildOf(owner)) {
                    nearest = hit.distance;
                }
            }

            return nearest;
        }
    }
}
