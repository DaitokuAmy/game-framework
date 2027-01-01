using UnityEngine;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// Transformを指定軸まわりにループ回転するコンポーネント
    /// </summary>
    public sealed class RotateTweenBehaviour : TweenBehaviour {
        [SerializeField, Tooltip("回転対象（未指定の場合は自身のTransform）")]
        private Transform _target;
        [SerializeField, Tooltip("回転軸")]
        private Vector3 _axis = Vector3.forward;
        [SerializeField, Tooltip("1サイクルで回転する角度")]
        private float _angle = 360.0f;
        [SerializeField, Tooltip("回転に使用する座標空間")]
        private Space _space = Space.Self;

        private Quaternion _initialRotation;

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override bool CanPreviewInEditor => true;
#endif

        /// <inheritdoc/>
        protected override Tweener CreateTweener(TweenPlayer tweenPlayer, float duration) {
            return tweenPlayer.RotateBy(GetTarget(), _axis, _angle, duration, _space);
        }

        /// <inheritdoc/>
        protected override void CaptureInitialState() {
            var target = GetTarget();
            _initialRotation = _space == Space.World ? target.rotation : target.localRotation;
        }

        /// <inheritdoc/>
        protected override void RestoreInitialState() {
            var target = GetTarget();
            if (_space == Space.World) {
                target.rotation = _initialRotation;
                return;
            }

            target.localRotation = _initialRotation;
        }

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override void RegisterPreviewProperties(ITweenPreviewPropertyRegistry registry) {
            var target = GetTarget();
            registry.Register(target, typeof(Transform), "m_LocalRotation.x");
            registry.Register(target, typeof(Transform), "m_LocalRotation.y");
            registry.Register(target, typeof(Transform), "m_LocalRotation.z");
            registry.Register(target, typeof(Transform), "m_LocalRotation.w");
        }
#endif

        /// <summary>
        /// 回転対象を取得する
        /// </summary>
        private Transform GetTarget() {
            return _target != null ? _target : transform;
        }
    }
}
