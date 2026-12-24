using System;
using SampleGame.OutGame.Application;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace SampleGame.OutGame.Infrastructure {
    /// <summary>
    /// Unity の Input Action を OutGame の操作通知に変換する
    /// </summary>
    public sealed class UnityUserInputSource : MonoBehaviour, IUserInputSource {
        [SerializeField, Tooltip("OutGame の入力アクション")]
        [FormerlySerializedAs("_actions")]
        private InputActionAsset _inputActionAsset;
        private InputAction _back;

        /// <inheritdoc/>
        public event Action BackRequested;

        /// <summary>
        /// コンポーネントが所有する入力を破棄する
        /// </summary>
        private void OnDestroy() {
            if (_back != null) {
                _back.performed -= OnBack;
                _back.Dispose();
            }
        }

        /// <inheritdoc/>
        public void Enable() {
            if (_back == null) {
                _back = _inputActionAsset.FindAction("OutGame/Back", throwIfNotFound: true).Clone();
                _back.performed += OnBack;
            }

            _back.Enable();
        }

        /// <inheritdoc/>
        public void Disable() => _back?.Disable();

        /// <summary>
        /// Back Action の実行を戻る操作として通知する
        /// </summary>
        /// <param name="context">Input System が通知したアクションの実行情報</param>
        private void OnBack(InputAction.CallbackContext context) => BackRequested?.Invoke();
    }
}
