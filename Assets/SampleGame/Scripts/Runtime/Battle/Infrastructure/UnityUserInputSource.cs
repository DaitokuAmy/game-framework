using GameFramework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// Unity の Input Action を Battle の入力通知に変換する
    /// </summary>
    public sealed class UnityUserInputSource : MonoBehaviour {
        private readonly ObservableEvent _backRequestedEvent = new();
        private readonly ObservableEvent _jumpRequestedEvent = new();
        private readonly ObservableEvent _shootRequestedEvent = new();
        private readonly ObservableEvent<Vector2> _moveChangedEvent = new();

        [SerializeField, Tooltip("Battle の入力アクション")]
        private InputActionAsset _inputActionAsset;

        private InputAction _back;
        private InputAction _move;
        private InputAction _jump;
        private InputAction _dodgeRoll;
        private InputAction _shoot;
        private InputAction _pulse;
        private InputAction _reload;
        private InputAction _look;

        /// <summary>回避ボタンが押されたか</summary>
        public bool DodgeRollRequested => _dodgeRoll.WasPressedThisFrame();
        /// <summary>射撃ボタンが押されているか</summary>
        public bool Shooting => _shoot.IsPressed();
        /// <summary>パルスボタンが押されたか</summary>
        public bool PulseRequested => _pulse.WasPressedThisFrame();
        /// <summary>手動装填が要求されたか</summary>
        public bool ReloadRequested => _reload.WasPressedThisFrame();
        /// <summary>戻る入力の通知</summary>
        public IReadOnlyObservableEvent BackRequestedEvent => _backRequestedEvent;
        /// <summary>ジャンプ入力の通知</summary>
        public IReadOnlyObservableEvent JumpRequestedEvent => _jumpRequestedEvent;
        /// <summary>射撃入力の通知</summary>
        public IReadOnlyObservableEvent ShootRequestedEvent => _shootRequestedEvent;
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

            if (_jump != null) {
                _jump.performed -= OnJump;
                _jump.Dispose();
                _jump = null;
            }

            if (_shoot != null) {
                _shoot.performed -= OnShoot;
                _shoot.Dispose();
                _shoot = null;
            }

            _dodgeRoll?.Dispose();
            _dodgeRoll = null;
            _pulse?.Dispose();
            _reload?.Dispose();
            _pulse = null;
            _reload = null;
            _look?.Dispose();
            _look = null;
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

            if (_jump == null) {
                _jump = _inputActionAsset.FindAction("Battle/Jump", throwIfNotFound: true).Clone();
                _jump.performed += OnJump;
            }

            if (_shoot == null) {
                _shoot = _inputActionAsset.FindAction("Battle/Shoot", throwIfNotFound: true).Clone();
                _shoot.performed += OnShoot;
            }

            _dodgeRoll ??= _inputActionAsset.FindAction("Battle/DodgeRoll", throwIfNotFound: true).Clone();
            _pulse ??= _inputActionAsset.FindAction("Battle/Pulse", throwIfNotFound: true).Clone();
            _reload ??= _inputActionAsset.FindAction("Battle/Reload", throwIfNotFound: true).Clone();
            _look ??= _inputActionAsset.FindAction("Battle/LookAt", throwIfNotFound: true).Clone();

            _back.Enable();
            _move.Enable();
            _jump.Enable();
            _dodgeRoll.Enable();
            _shoot.Enable();
            _pulse.Enable();
            _reload.Enable();
            _look.Enable();
        }

        /// <summary>
        /// 入力を無効にする
        /// </summary>
        public void Disable() {
            _back?.Disable();
            _move?.Disable();
            _jump?.Disable();
            _dodgeRoll?.Disable();
            _shoot?.Disable();
            _pulse?.Disable();
            _reload?.Disable();
            _look?.Disable();
        }

        /// <summary>
        /// カメラ操作の現在値と入力単位を取得する
        /// </summary>
        /// <param name="isPointerDelta">ポインター移動量を取得した場合はtrue</param>
        public Vector2 ReadLookInput(out bool isPointerDelta) {
            isPointerDelta = _look?.activeControl?.device is Mouse;
            return _look?.ReadValue<Vector2>() ?? Vector2.zero;
        }

        /// <summary>
        /// 現在の移動入力を取得する
        /// </summary>
        public Vector2 ReadMoveInput() => _move.ReadValue<Vector2>();

        /// <summary>
        /// Back Action の実行を戻る操作として通知する
        /// </summary>
        /// <param name="context">Input System が通知したアクションの実行情報</param>
        private void OnBack(InputAction.CallbackContext context) => _backRequestedEvent.Invoke();

        /// <summary>
        /// Jump Action の実行を通知する
        /// </summary>
        /// <param name="context">Input System が通知したアクションの実行情報</param>
        private void OnJump(InputAction.CallbackContext context) => _jumpRequestedEvent.Invoke();

        /// <summary>
        /// Shoot Action の実行を通知する
        /// </summary>
        /// <param name="context">Input System が通知したアクションの実行情報</param>
        private void OnShoot(InputAction.CallbackContext context) => _shootRequestedEvent.Invoke();

        /// <summary>
        /// 現在の移動入力を通知する
        /// </summary>
        /// <param name="context">Input System が通知したアクションの実行情報</param>
        private void OnMoveChanged(InputAction.CallbackContext context) => _moveChangedEvent.Invoke(context.ReadValue<Vector2>());
    }
}
