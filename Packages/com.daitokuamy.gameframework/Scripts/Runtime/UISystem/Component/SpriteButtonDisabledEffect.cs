using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>
    /// ボタンの操作可否に応じて対象ImageのSpriteを切り替える
    /// </summary>
    public sealed class SpriteButtonDisabledEffect : ButtonDisabledEffect {
        [SerializeField, Tooltip("Spriteを切り替えるImage")]
        private Image[] _images = Array.Empty<Image>();

        [SerializeField, Tooltip("操作不可時に表示するSprite")]
        private Sprite _disabledSprite;

        private readonly Dictionary<Image, Sprite> _normalSprites = new();

        /// <inheritdoc/>
        public override void SetDisabled(bool disabled) {
            if (disabled) {
                foreach (var image in _images) {
                    if (image != null && _normalSprites.TryAdd(image, image.sprite)) {
                        image.sprite = _disabledSprite;
                    }
                }

                return;
            }

            foreach (var (image, sprite) in _normalSprites) {
                if (image != null) {
                    image.sprite = sprite;
                }
            }

            _normalSprites.Clear();
        }
    }
}
