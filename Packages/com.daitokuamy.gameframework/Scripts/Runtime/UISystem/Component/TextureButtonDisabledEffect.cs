using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>
    /// ボタンの操作可否に応じて対象RawImageのTextureを切り替える
    /// </summary>
    public sealed class TextureButtonDisabledEffect : ButtonDisabledEffect {
        [SerializeField, Tooltip("Textureを切り替えるRawImage")]
        private RawImage[] _rawImages = Array.Empty<RawImage>();

        [SerializeField, Tooltip("操作不可時に表示するTexture")]
        private Texture _disabledTexture;

        private readonly Dictionary<RawImage, Texture> _normalTextures = new();

        /// <inheritdoc/>
        public override void SetDisabled(bool disabled) {
            if (disabled) {
                foreach (var rawImage in _rawImages) {
                    if (rawImage != null && _normalTextures.TryAdd(rawImage, rawImage.texture)) {
                        rawImage.texture = _disabledTexture;
                    }
                }

                return;
            }

            foreach (var (rawImage, texture) in _normalTextures) {
                if (rawImage != null) {
                    rawImage.texture = texture;
                }
            }

            _normalTextures.Clear();
        }
    }
}
