using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>
    /// ボタンが操作不可の間、対象GraphicのMaterialを切り替える
    /// </summary>
    public sealed class MaterialButtonDisabledEffect : ButtonDisabledEffect {
        [SerializeField, Tooltip("操作不可時のMaterial")]
        private Material _disabledMaterial;

        [SerializeField, Tooltip("このMaterialを適用するGraphic")]
        private Graphic[] _graphics = Array.Empty<Graphic>();

        private readonly Dictionary<Graphic, Material> _normalMaterials = new();
        private bool _isDisabled;

        /// <inheritdoc/>
        public override void SetDisabled(bool disabled) {
            if (_isDisabled == disabled) {
                return;
            }

            if (disabled) {
                ApplyDisabledMaterials();
            }
            else {
                RestoreNormalMaterials();
            }

            _isDisabled = disabled;
        }

        /// <summary>
        /// Graphicごとに現在のMaterialを保存し、無効時のMaterialを適用する
        /// </summary>
        private void ApplyDisabledMaterials() {
            foreach (var graphic in _graphics) {
                if (graphic != null && _normalMaterials.TryAdd(graphic, graphic.material)) {
                    graphic.material = _disabledMaterial;
                }
            }
        }

        /// <summary>
        /// Graphicごとに保存したMaterialを復元する
        /// </summary>
        private void RestoreNormalMaterials() {
            foreach (var (graphic, material) in _normalMaterials) {
                if (graphic != null) {
                    graphic.material = material;
                }
            }

            _normalMaterials.Clear();
        }
    }
}
