using GameFramework.CollisionSystem;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// プレイヤーのカプセルの足元で接地面を観測する
    /// </summary>
    internal sealed class PlayerGroundContactQuery : IContactSensorQuery<SurfaceHit> {
        /// <summary>カプセル下端からキャスト開始位置までの余裕</summary>
        private const float StartOffset = 0.10f;
        /// <summary>カプセル下端より下を観測する余裕</summary>
        private const float ContactTolerance = 0.04f;
        /// <summary>床面として扱う最小の上向き法線成分</summary>
        private const float MinimumGroundNormalY = 0.5f;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly CharacterController _controller;

        /// <summary>
        /// 観測位置と半径を決めるコントローラーを受け取る
        /// </summary>
        /// <param name="controller">プレイヤーの CharacterController</param>
        public PlayerGroundContactQuery(CharacterController controller) {
            _controller = controller;
        }

        /// <inheritdoc/>
        public ContactObservation<SurfaceHit> Observe() {
            if (_controller == null || !_controller.enabled || !_controller.gameObject.activeInHierarchy) {
                return ContactObservation<SurfaceHit>.NoDetection;
            }

            var bounds = _controller.bounds;
            var radius = _controller.radius * 0.8f;
            var origin = new Vector3(bounds.center.x, bounds.min.y + radius + StartOffset, bounds.center.z);
            var distance = StartOffset + _controller.skinWidth + ContactTolerance;
            var layers = Physics.DefaultRaycastLayers & ~(1 << LayerUtility.GetLayer(LayerType.BeamTarget));
            var count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, _hits, distance, layers, QueryTriggerInteraction.Ignore);
            var nearestDistance = float.PositiveInfinity;
            var surface = default(SurfaceHit);
            for (var i = 0; i < count; i++) {
                var hit = _hits[i];
                if (hit.normal.y < MinimumGroundNormalY || hit.distance >= nearestDistance || hit.collider.transform.IsChildOf(_controller.transform)) {
                    continue;
                }

                nearestDistance = hit.distance;
                surface = new SurfaceHit(hit.point, hit.normal, hit.distance);
            }

            return float.IsPositiveInfinity(nearestDistance) ? ContactObservation<SurfaceHit>.NoDetection : ContactObservation<SurfaceHit>.Detected(surface);
        }
    }
}
