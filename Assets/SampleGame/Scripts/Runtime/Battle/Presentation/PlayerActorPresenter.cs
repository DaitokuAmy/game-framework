using System;
using GameFramework;
using GameFramework.ActorSystem;
using SampleGame.Battle.Application;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// プレイヤー Actor の表示ポートを提供する Presenter
    /// </summary>
    public sealed class PlayerActorPresenter : IPlayerActorViewPort, IActorPresenter {
        private readonly DisposableScope _bindingScope = new();
        private readonly BattleCharacterActorView _view;
        private readonly BattleCharacterActorView.IViewModel _viewModel;

        /// <summary>
        /// プレイヤーの表示と表示状態を受け取る
        /// </summary>
        /// <param name="view">プレイヤー Actor の View</param>
        /// <param name="viewModel">プレイヤー Actor の表示状態</param>
        public PlayerActorPresenter(BattleCharacterActorView view, BattleCharacterActorView.IViewModel viewModel) {
            _view = view;
            _viewModel = viewModel;
        }

        /// <inheritdoc/>
        public Transform GetCameraTarget() => _view.Transform;

        /// <inheritdoc/>
        public Transform GetBodyTransform() => _view.Transform;

        /// <inheritdoc/>
        public float GetVerticalVelocity() => _view.VerticalVelocity;

        /// <inheritdoc/>
        public void Jump(float speed) {
            _view.SetVerticalVelocity(speed);
            _view.PlayJumpAsync();
        }

        /// <inheritdoc/>
        public void Shoot() => _view.PlayShootAsync();

        /// <inheritdoc/>
        public void Reload(float duration) => _view.PlayReloadAsync(duration);

        /// <inheritdoc/>
        public void EndReload() => _view.EndReload();

        /// <inheritdoc/>
        public void ShowResult(bool won) => _view.ShowResult(won);

        /// <inheritdoc/>
        public void ReactToHit() => _view.PlayHitReactionAsync();

        /// <inheritdoc/>
        public void SetMoveInput(Vector3 input) => _view.SetMoveInput(input);

        /// <inheritdoc/>
        public void SetAimDirection(Vector3 direction) => _view.SetAimDirection(direction);

        /// <inheritdoc/>
        void IActorLifecycle.Activate() => _view.Bind(_viewModel, _bindingScope);

        /// <inheritdoc/>
        void IActorLifecycle.Deactivate() => _bindingScope.Clear();

        /// <inheritdoc/>
        void IActorPresenter.Tick(float deltaTime) {
        }

        /// <inheritdoc/>
        void IActorPresenter.LateTick(float deltaTime) {
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() => _bindingScope.Dispose();
    }
}
