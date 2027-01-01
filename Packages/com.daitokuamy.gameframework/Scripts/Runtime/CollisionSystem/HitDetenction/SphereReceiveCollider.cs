using UnityEngine;

namespace GameFramework.CollisionSystem {
    /// <summary>
    /// HitDetection に登録できる球形の受け判定。Transform の最大軸倍率で半径を補正する
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SphereReceiveCollider : MonoBehaviour, IReceiveCollider {
        [SerializeField, Tooltip("ローカル空間での中心")]
        private Vector3 _center;
        [SerializeField, Min(0.0f), Tooltip("ローカル空間での半径")]
        private float _radius = 0.5f;

        /// <summary>ワールド空間での中心</summary>
        public Vector3 Center => transform.TransformPoint(_center);
        /// <inheritdoc/>
        public float Radius {
            get {
                var scale = transform.lossyScale;
                return _radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            }
        }
        /// <inheritdoc/>
        Vector3 IReceiveCollider.Start => Center;
        /// <inheritdoc/>
        Vector3 IReceiveCollider.End => Center;

        /// <summary>
        /// 選択中に登録時と同じ球を表示する
        /// </summary>
        private void OnDrawGizmosSelected() {
            var color = Gizmos.color;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(Center, Radius);
            Gizmos.color = color;
        }
    }
}
