using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>ボタンと親 CanvasGroup の操作可否を演出へ反映する</summary>
    /// <remarks>同じ GameObject 上の演出に、初期状態と操作可否の変化を伝える</remarks>
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class ButtonDisabledEffectController : MonoBehaviour {
        private Button _button;
        private ButtonDisabledEffect[] _effects;
        private bool _disabled;

        /// <summary>ボタンを取得する</summary>
        private void Awake() {
            _button = GetComponent<Button>();
        }

        /// <summary>有効化時の操作可否を反映する</summary>
        private void OnEnable() {
            _effects = GetComponents<ButtonDisabledEffect>();
            ApplyDisabled(!_button.isActiveAndEnabled || !_button.IsInteractable());
        }

        /// <summary>操作可否が変わったときに演出を更新する</summary>
        private void LateUpdate() {
            var disabled = !_button.isActiveAndEnabled || !_button.IsInteractable();
            if (_disabled != disabled) {
                ApplyDisabled(disabled);
            }
        }

        /// <summary>操作不可時の演出を解除する</summary>
        private void OnDisable() {
            if (_disabled) {
                ApplyDisabled(false);
            }
        }

        /// <summary>操作可否をすべての演出へ反映する</summary>
        /// <param name="disabled">操作不可か</param>
        private void ApplyDisabled(bool disabled) {
            _disabled = disabled;
            for (var i = 0; i < _effects.Length; i++) {
                // 変更が重なった場合も、適用時の状態へ逆順で復元する
                var index = disabled ? i : _effects.Length - 1 - i;
                var effect = _effects[index];
                if (effect != null) {
                    effect.SetDisabled(disabled);
                }
            }
        }
    }
}
