using UnityEngine;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// Transformを指定倍率までループ拡縮するコンポーネント
    /// </summary>
    public sealed class ScaleTweenBehaviour : TweenBehaviour {
        [SerializeField, Tooltip("拡縮対象（未指定の場合は自身のTransform）")]
        private Transform _target;
        [SerializeField, Tooltip("開始スケールに掛ける倍率")]
        private Vector3 _scaleMultiplier = Vector3.one * 1.1f;

        private Vector3 _initialScale;

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override bool CanPreviewInEditor => true;
#endif

        /// <inheritdoc/>
        protected override Tweener CreateTweener(TweenPlayer tweenPlayer, float duration) {
            return tweenPlayer.ScaleTo(GetTarget(), Vector3.Scale(_initialScale, _scaleMultiplier), duration);
        }

        /// <inheritdoc/>
        protected override void CaptureInitialState() {
            _initialScale = GetTarget().localScale;
        }

        /// <inheritdoc/>
        protected override void RestoreInitialState() {
            GetTarget().localScale = _initialScale;
        }

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override void RegisterPreviewProperties(ITweenPreviewPropertyRegistry registry) {
            var target = GetTarget();
            registry.Register(target, typeof(Transform), "m_LocalScale.x");
            registry.Register(target, typeof(Transform), "m_LocalScale.y");
            registry.Register(target, typeof(Transform), "m_LocalScale.z");
        }
#endif

        /// <summary>
        /// 拡縮対象を取得する
        /// </summary>
        private Transform GetTarget() {
            return _target != null ? _target : transform;
        }
    }
}
