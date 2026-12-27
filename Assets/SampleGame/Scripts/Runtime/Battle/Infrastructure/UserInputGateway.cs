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
        private SessionUseCase _sessionUseCase;
        [Inject]
        private PlayerUseCase _playerUseCase;
        [Inject]
        private CameraUseCase _cameraUseCase;
        [Inject]
        private UpdateScheduler _scheduler;
        private DisposableScope _inputScope;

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
            _inputSource.BackRequestedEvent.Subscribe(OnBackRequested).RegisterTo(scope);
            _inputSource.MoveChangedEvent.Subscribe(OnMoveChanged).RegisterTo(scope);
            _inputSource.JumpRequestedEvent.Subscribe(_playerUseCase.Jump).RegisterTo(scope);
            _inputSource.ShootRequestedEvent.Subscribe(_playerUseCase.Shoot).RegisterTo(scope);
            _scheduler.RegisterUpdate(UpdateOrder.Input, Tick).RegisterTo(scope);
            _inputSource.Enable();
        }

        /// <inheritdoc/>
        public void Disable() {
            _inputSource.Disable();
            _inputScope?.Dispose();
            _inputScope = null;
        }

        /// <summary>
        /// カメラ入力を反映してから継続移動を更新する
        /// </summary>
        private void Tick() {
            var lookInput = _inputSource.ReadLookInput(out var isPointerDelta);
            _cameraUseCase.Look(lookInput, isPointerDelta, Time.deltaTime);
            _playerUseCase.TickMove();
        }

        /// <summary>
        /// 戻る入力を UseCase に渡す
        /// </summary>
        private void OnBackRequested() => _sessionUseCase.Back();

        /// <summary>
        /// 移動入力を UseCase に渡す
        /// </summary>
        /// <param name="input">カメラ基準の右方向と前方向の入力</param>
        private void OnMoveChanged(Vector2 input) => _playerUseCase.Move(input);
    }
}
