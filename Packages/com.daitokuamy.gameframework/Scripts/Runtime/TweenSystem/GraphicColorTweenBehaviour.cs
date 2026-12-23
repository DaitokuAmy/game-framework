using System;
using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// Graphicのcolorをループ補間するコンポーネント
    /// </summary>
    public sealed class GraphicColorTweenBehaviour : TweenBehaviour {
        [SerializeField, Tooltip("補間対象（未指定の場合は自身のGraphic）")]
        private Graphic _target;
        [SerializeField, Tooltip("補間先の色")]
        private Color _color = Color.white;

        private Color _initialColor;

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override bool CanPreviewInEditor => true;
#endif

        /// <inheritdoc/>
        protected override Tweener CreateTweener(TweenPlayer tweenPlayer, float duration) {
            return tweenPlayer.GraphicColorTo(GetTarget(), _color, duration);
        }

        /// <inheritdoc/>
        protected override void CaptureInitialState() {
            _initialColor = GetTarget().color;
        }

        /// <inheritdoc/>
        protected override void RestoreInitialState() {
            GetTarget().color = _initialColor;
        }

#if UNITY_EDITOR
        /// <inheritdoc/>
        protected override void RegisterPreviewProperties(ITweenPreviewPropertyRegistry registry) {
            var target = GetTarget();
            registry.Register(target, typeof(Graphic), "m_Color.r");
            registry.Register(target, typeof(Graphic), "m_Color.g");
            registry.Register(target, typeof(Graphic), "m_Color.b");
            registry.Register(target, typeof(Graphic), "m_Color.a");
        }
#endif

        /// <summary>
        /// 補間対象を取得する
        /// </summary>
        private Graphic GetTarget() {
            var target = _target != null ? _target : GetComponent<Graphic>();
            if (target == null) {
                throw new InvalidOperationException($"{nameof(GraphicColorTweenBehaviour)} requires a Graphic target.");
            }

            return target;
        }
    }
}
