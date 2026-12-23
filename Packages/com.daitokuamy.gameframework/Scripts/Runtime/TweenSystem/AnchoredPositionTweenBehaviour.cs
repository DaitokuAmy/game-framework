using UnityEngine;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// RectTransformを指定量だけループ移動するコンポーネント
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class AnchoredPositionTweenBehaviour : TweenBehaviour {
        [SerializeField, Tooltip("移動対象（未指定の場合は自身のRectTransform）")]
        private RectTransform _target;
        [SerializeField, Tooltip("1サイクルで移動する量")]
        private Vector2 _offset = Vector2.up;

        private Vector2 _initialPosition;

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override bool CanPreviewInEditor => true;
#endif

        /// <inheritdoc/>
        protected override Tweener CreateTweener(TweenPlayer tweenPlayer, float duration) {
            return tweenPlayer.AnchoredPositionTo(GetTarget(), _initialPosition + _offset, duration);
        }

        /// <inheritdoc/>
        protected override void CaptureInitialState() {
            _initialPosition = GetTarget().anchoredPosition;
        }

        /// <inheritdoc/>
        protected override void RestoreInitialState() {
            GetTarget().anchoredPosition = _initialPosition;
        }

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override void RegisterPreviewProperties(ITweenPreviewPropertyRegistry registry) {
            var target = GetTarget();
            registry.Register(target, typeof(RectTransform), "m_AnchoredPosition.x");
            registry.Register(target, typeof(RectTransform), "m_AnchoredPosition.y");
        }
#endif

        /// <summary>
        /// 移動対象を取得する
        /// </summary>
        private RectTransform GetTarget() {
            return _target != null ? _target : (RectTransform)transform;
        }
    }
}
