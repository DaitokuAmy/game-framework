using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>
    /// ボタンが操作不可の間、指定されたGraphicの色を切り替える
    /// </summary>
    public sealed class ColorTintButtonDisabledEffect : ButtonDisabledEffect {
        [SerializeField, Tooltip("操作不可時に適用する色")]
        private Color _disabledColor = Color.gray;

        [SerializeField, Tooltip("色を切り替えるGraphic")]
        private Graphic[] _graphics = Array.Empty<Graphic>();

        private readonly Dictionary<Graphic, Color> _normalColors = new();

        /// <inheritdoc/>
        public override void SetDisabled(bool disabled) {
            if (disabled) {
                foreach (var graphic in _graphics) {
                    if (graphic != null && _normalColors.TryAdd(graphic, graphic.color)) {
                        graphic.color = _disabledColor;
                    }
                }

                return;
            }

            foreach (var (graphic, color) in _normalColors) {
                if (graphic != null) {
                    graphic.color = color;
                }
            }

            _normalColors.Clear();
        }
    }
}
