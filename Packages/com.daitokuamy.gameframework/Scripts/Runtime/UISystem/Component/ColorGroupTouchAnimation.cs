using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// タッチ入力に応じてColorGroupを押下色へ補間し、離した際に元の色へ戻す
    /// </summary>
    public sealed class ColorGroupTouchAnimation : TouchAnimation {
        [Space]
        [SerializeField, Tooltip("色を制御するColorGroup")]
        private ColorGroup _colorGroup;
        [SerializeField, Tooltip("TouchDown時のグループ色")]
        private Color _downColor = new(0.784f, 0.784f, 0.784f, 1.0f);
        private Color _originalColor;
        private bool _hasOriginalColor;

        /// <summary>
        /// TouchDown時のグループ色
        /// </summary>
        public Color DownColor {
            get => _downColor;
            set => _downColor = value;
        }

        /// <inheritdoc/>
        protected override void ApplyAnimation(bool isDown, float ratio) {
            if (isDown && !_hasOriginalColor) {
                _originalColor = _colorGroup.Color;
                _hasOriginalColor = true;
            }

            if (!_hasOriginalColor) {
                return;
            }

            var targetColor = isDown ? _downColor : _originalColor;
            _colorGroup.Color = ratio >= 1.0f ? targetColor : Color.Lerp(_colorGroup.Color, targetColor, ratio);
            if (!isDown && ratio >= 1.0f) {
                _hasOriginalColor = false;
            }
        }
    }
}
