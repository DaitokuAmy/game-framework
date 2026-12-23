using UnityEngine;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// CanvasGroupのalphaをループ補間するコンポーネント
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class CanvasGroupAlphaTweenBehaviour : TweenBehaviour {
        [SerializeField, Tooltip("補間対象（未指定の場合は自身のCanvasGroup）")]
        private CanvasGroup _target;
        [SerializeField, Range(0.0f, 1.0f), Tooltip("補間先のalpha")]
        private float _alpha;

        private float _initialAlpha;

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override bool CanPreviewInEditor => true;
#endif

        /// <inheritdoc/>
        protected override Tweener CreateTweener(TweenPlayer tweenPlayer, float duration) {
            return tweenPlayer.CanvasGroupAlphaTo(GetTarget(), _alpha, duration);
        }

        /// <inheritdoc/>
        protected override void CaptureInitialState() {
            _initialAlpha = GetTarget().alpha;
        }

        /// <inheritdoc/>
        protected override void RestoreInitialState() {
            GetTarget().alpha = _initialAlpha;
        }

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override void RegisterPreviewProperties(ITweenPreviewPropertyRegistry registry) {
            registry.Register(GetTarget(), typeof(CanvasGroup), "m_Alpha");
        }
#endif

        /// <summary>
        /// 補間対象を取得する
        /// </summary>
        private CanvasGroup GetTarget() {
            return _target != null ? _target : GetComponent<CanvasGroup>();
        }
    }
}
