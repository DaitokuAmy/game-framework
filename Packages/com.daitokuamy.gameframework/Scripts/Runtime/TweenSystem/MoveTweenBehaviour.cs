using UnityEngine;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// Transformを指定量だけループ移動するコンポーネント
    /// </summary>
    public sealed class MoveTweenBehaviour : TweenBehaviour {
        [SerializeField, Tooltip("移動対象（未指定の場合は自身のTransform）")]
        private Transform _target;
        [SerializeField, Tooltip("1サイクルで移動する量")]
        private Vector3 _offset = Vector3.up;
        [SerializeField, Tooltip("移動に使用する座標空間")]
        private Space _space = Space.Self;

        private Vector3 _initialPosition;

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override bool CanPreviewInEditor => true;
#endif

        /// <inheritdoc/>
        protected override Tweener CreateTweener(TweenPlayer tweenPlayer, float duration) {
            return tweenPlayer.MoveTo(GetTarget(), _initialPosition + _offset, duration, _space);
        }

        /// <inheritdoc/>
        protected override void CaptureInitialState() {
            var target = GetTarget();
            _initialPosition = _space == Space.World ? target.position : target.localPosition;
        }

        /// <inheritdoc/>
        protected override void RestoreInitialState() {
            var target = GetTarget();
            if (_space == Space.World) {
                target.position = _initialPosition;
                return;
            }

            target.localPosition = _initialPosition;
        }

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override void RegisterPreviewProperties(ITweenPreviewPropertyRegistry registry) {
            var target = GetTarget();
            registry.Register(target, typeof(Transform), "m_LocalPosition.x");
            registry.Register(target, typeof(Transform), "m_LocalPosition.y");
            registry.Register(target, typeof(Transform), "m_LocalPosition.z");
        }
#endif

        /// <summary>
        /// 移動対象を取得する
        /// </summary>
        private Transform GetTarget() {
            return _target != null ? _target : transform;
        }
    }
}
