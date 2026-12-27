using GameFramework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// Unity の Input Action を Battle の入力通知に変換する
    /// </summary>
    public sealed class UnityUserInputSource : MonoBehaviour {
        private readonly ObservableEvent _backRequestedEvent = new();
        private readonly ObservableEvent<Vector2> _moveChangedEvent = new();

        [SerializeField, Tooltip("Battle の入力アクション")]
        private InputActionAsset _inputActionAsset;

        private InputAction _back;
        private InputAction _move;

        /// <summary>戻る入力の通知</summary>
        public IReadOnlyObservableEvent BackRequestedEvent => _backRequestedEvent;
        /// <summary>移動入力の変更通知</summary>
        public IReadOnlyObservableEvent<Vector2> MoveChangedEvent => _moveChangedEvent;

        /// <summary>
        /// コンポーネントが所有する入力を破棄する
        /// </summary>
        private void OnDestroy() {
            if (_back != null) {
                _back.performed -= OnBack;
                _back.Dispose();
                _back = null;
            }

            if (_move != null) {
                _move.performed -= OnMoveChanged;
                _move.canceled -= OnMoveChanged;
                _move.Dispose();
                _move = null;
            }
        }

        /// <summary>
        /// 入力を有効にする
        /// </summary>
        public void Enable() {
            if (_back == null) {
                _back = _inputActionAsset.FindAction("Battle/Back", throwIfNotFound: true).Clone();
                _back.performed += OnBack;
            }

            if (_move == null) {
                _move = _inputActionAsset.FindAction("Battle/Move", throwIfNotFound: true).Clone();
                _move.performed += OnMoveChanged;
                _move.canceled += OnMoveChanged;
            }

            _back.Enable();
            _move.Enable();
        }

        /// <summary>
        /// 入力を無効にする
        /// </summary>
        public void Disable() {
            _back?.Disable();
            _move?.Disable();
        }

        /// <summary>
        /// Back Action の実行を戻る操作として通知する
        /// </summary>
        /// <param name="context">Input System が通知したアクションの実行情報</param>
        private void OnBack(InputAction.CallbackContext context) => _backRequestedEvent.Invoke();

        /// <summary>
        /// 現在の移動入力を通知する
        /// </summary>
        /// <param name="context">Input System が通知したアクションの実行情報</param>
        private void OnMoveChanged(InputAction.CallbackContext context) => _moveChangedEvent.Invoke(context.ReadValue<Vector2>());
    }
}
