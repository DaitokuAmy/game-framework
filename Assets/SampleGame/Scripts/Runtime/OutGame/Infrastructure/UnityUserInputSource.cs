using GameFramework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SampleGame.OutGame.Infrastructure {
    /// <summary>
    /// Unity の Input Action を OutGame の入力通知に変換する
    /// </summary>
    public sealed class UnityUserInputSource : MonoBehaviour {
        private readonly ObservableEvent _backRequestedEvent = new();

        [SerializeField, Tooltip("OutGame の入力アクション")]
        private InputActionAsset _inputActionAsset;

        private InputAction _back;

        /// <summary>戻る入力の通知</summary>
        public IReadOnlyObservableEvent BackRequestedEvent => _backRequestedEvent;

        /// <summary>
        /// コンポーネントが所有する入力を破棄する
        /// </summary>
        private void OnDestroy() {
            if (_back != null) {
                _back.performed -= OnBack;
                _back.Dispose();
            }
        }

        /// <summary>
        /// 入力を有効にする
        /// </summary>
        public void Enable() {
            if (_back == null) {
                _back = _inputActionAsset.FindAction("OutGame/Back", throwIfNotFound: true).Clone();
                _back.performed += OnBack;
            }

            _back.Enable();
        }

        /// <summary>
        /// 入力を無効にする
        /// </summary>
        public void Disable() => _back?.Disable();

        /// <summary>
        /// Back Action の実行を戻る操作として通知する
        /// </summary>
        /// <param name="context">Input System が通知したアクションの実行情報</param>
        private void OnBack(InputAction.CallbackContext context) => _backRequestedEvent.Invoke();
    }
}
