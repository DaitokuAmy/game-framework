using System;
using SampleGame.OutGame.Application;
using VContainer;

namespace SampleGame.OutGame.Infrastructure {
    /// <summary>
    /// OutGame のユーザー入力を UseCase の操作に変換する
    /// </summary>
    public sealed class UserInputGateway : IUserInputGateway {
        private readonly UnityUserInputSource _inputSource;

        [Inject]
        private SortieUseCase _useCase;
        private IDisposable _backSubscription;

        /// <summary>
        /// ユーザー入力の通知元を設定する
        /// </summary>
        /// <param name="inputSource">入力アクションの通知元</param>
        public UserInputGateway(UnityUserInputSource inputSource) {
            _inputSource = inputSource;
        }

        /// <inheritdoc/>
        public void Enable() {
            if (_backSubscription != null) {
                return;
            }

            _inputSource.Enable();
            _backSubscription = _inputSource.BackRequestedEvent.Subscribe(OnBackRequested);
        }

        /// <inheritdoc/>
        public void Disable() {
            _backSubscription?.Dispose();
            _backSubscription = null;
            _inputSource.Disable();
        }

        /// <summary>
        /// 戻る入力を UseCase に渡す
        /// </summary>
        private void OnBackRequested() => _useCase.Back();
    }
}