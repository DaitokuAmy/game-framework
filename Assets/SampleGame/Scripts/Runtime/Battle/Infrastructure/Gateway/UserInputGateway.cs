using GameFramework;
using SampleGame.Battle.Application;
using SampleGameEngine;
using UnityEngine;
using VContainer;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// Battle のユーザー入力を UseCase の操作に変換する
    /// </summary>
    public sealed class UserInputGateway : IUserInputGateway {
        private readonly UnityUserInputSource _inputSource;

        [Inject]
        private PauseUseCase _pauseUseCase;
        [Inject]
        private PlayerUseCase _playerUseCase;
        [Inject]
        private CameraUseCase _cameraUseCase;
        [Inject]
        private UpdateScheduler _scheduler;
        [Inject]
        private BattleFlowUseCase _battleFlowUseCase;
        [Inject]
        private WeaponUseCase _weaponUseCase;

        private CursorLockMode _previousLock;
        private bool _previousVisibility;
        private bool _shootRequested;
        private bool _gameplayPaused;
        private bool _debugMenuVisible;
        private bool _waitForShootRelease;
        private DisposableScope _inputScope;

        /// <summary>ポーズまたはデバッグメニューが戦闘入力を止めているか</summary>
        private bool IsGameplayBlocked => _gameplayPaused || _debugMenuVisible;

        /// <summary>
        /// ユーザー入力の通知元を設定する
        /// </summary>
        /// <param name="inputSource">入力アクションの通知元</param>
        public UserInputGateway(UnityUserInputSource inputSource) {
            _inputSource = inputSource;
        }

        /// <inheritdoc/>
        public void Enable() {
            if (_inputScope != null) {
                return;
            }

            var scope = new DisposableScope();
            _inputScope = scope;
            _previousLock = Cursor.lockState;
            _previousVisibility = Cursor.visible;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            _inputSource.BackRequestedEvent.Subscribe(OnBackRequested).RegisterTo(scope);
            _inputSource.MoveChangedEvent.Subscribe(OnMoveChanged).RegisterTo(scope);
            _inputSource.JumpRequestedEvent.Subscribe(OnJumpRequested).RegisterTo(scope);
            _inputSource.ShootRequestedEvent.Subscribe(OnShootRequested).RegisterTo(scope);
            _scheduler.RegisterUpdate(UpdateOrder.Input, Tick).RegisterTo(scope);
            _inputSource.Enable();
        }

        /// <inheritdoc/>
        public void SetGameplayPaused(bool paused) {
            if (_inputScope == null) {
                return;
            }

            _gameplayPaused = paused;
            RefreshGameplayInput();
        }

        /// <inheritdoc/>
        public void SetDebugMenuVisible(bool visible) {
            if (_inputScope == null || _debugMenuVisible == visible) {
                return;
            }

            _debugMenuVisible = visible;
            RefreshGameplayInput();
        }

        /// <inheritdoc/>
        public void ReleaseCursor() {
            if (_inputScope == null) {
                return;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <inheritdoc/>
        public void Disable() {
            if (_inputScope == null) {
                return;
            }

            Cursor.lockState = _previousLock;
            Cursor.visible = _previousVisibility;
            _shootRequested = false;
            _gameplayPaused = false;
            _debugMenuVisible = false;
            _waitForShootRelease = false;
            _inputSource.Disable();
            _inputScope?.Dispose();
            _inputScope = null;
        }

        /// <summary>
        /// 現在の画面に合わせてカーソルと戦闘入力を更新する
        /// </summary>
        private void RefreshGameplayInput() {
            _shootRequested = false;
            if (IsGameplayBlocked || _battleFlowUseCase.Finished) {
                ReleaseCursor();
                _playerUseCase.Move(Vector2.zero);
                _weaponUseCase.SetFireInput(false, false, false);
                return;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            _waitForShootRelease = _inputSource.Shooting;
            _playerUseCase.Move(_inputSource.ReadMoveInput());
        }

        /// <summary>
        /// カメラ入力を反映してから継続移動を更新する
        /// </summary>
        private void Tick() {
            if (IsGameplayBlocked || _battleFlowUseCase.Finished) {
                return;
            }

            var lookInput = _inputSource.ReadLookInput(out var isPointerDelta);
            _cameraUseCase.Look(lookInput, isPointerDelta, Time.deltaTime);
            _playerUseCase.TickMove();
            if (_inputSource.DodgeRollRequested) {
                _playerUseCase.DodgeRoll();
            }

            var shooting = _inputSource.Shooting;
            _waitForShootRelease &= shooting;
            _weaponUseCase.SetFireInput(!_waitForShootRelease && (_shootRequested || shooting), _inputSource.PulseRequested, _inputSource.ReloadRequested);
            _shootRequested = false;
        }

        /// <summary>
        /// 短い射撃入力を更新まで保持する
        /// </summary>
        private void OnShootRequested() {
            if (!IsGameplayBlocked && !_waitForShootRelease) {
                _shootRequested = true;
            }
        }

        /// <summary>
        /// 戦闘中のジャンプ要求を渡す
        /// </summary>
        private void OnJumpRequested() {
            if (!IsGameplayBlocked && !_battleFlowUseCase.Finished) {
                _playerUseCase.Jump();
            }
        }

        /// <summary>
        /// 戻る入力を UseCase に渡す
        /// </summary>
        private void OnBackRequested() {
            if (!_debugMenuVisible) {
                _pauseUseCase.Back(_inputScope.Token);
            }
        }

        /// <summary>
        /// 移動入力を UseCase に渡す
        /// </summary>
        /// <param name="input">カメラ基準の右方向と前方向の入力</param>
        private void OnMoveChanged(Vector2 input) {
            if (!IsGameplayBlocked && !_battleFlowUseCase.Finished) {
                _playerUseCase.Move(input);
            }
        }
    }
}
