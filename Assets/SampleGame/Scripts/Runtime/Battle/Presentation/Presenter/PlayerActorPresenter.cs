using GameFramework;
using Cysharp.Threading.Tasks;
using GameFramework.ActorSystem;
using SampleGame.Battle.Application;
using SampleGame.Presentation;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// プレイヤー Actor の表示ポートを提供する Presenter
    /// </summary>
    public sealed class PlayerActorPresenter : ActorPresenter, IPlayerActorViewPort {
        private readonly BattleCharacterActorView _view;
        private readonly BattleCharacterActorView.IViewModel _viewModel;
        private readonly AudioManager _audioManager;

        /// <summary>
        /// プレイヤーの表示と表示状態を受け取る
        /// </summary>
        /// <param name="view">プレイヤー Actor の View</param>
        /// <param name="viewModel">プレイヤー Actor の表示状態</param>
        /// <param name="audioManager">アクションの SE 再生先</param>
        public PlayerActorPresenter(BattleCharacterActorView view, BattleCharacterActorView.IViewModel viewModel, AudioManager audioManager) {
            _view = view;
            _viewModel = viewModel;
            _audioManager = audioManager;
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
        public void DodgeRoll(Vector3 travel, float duration) => _view.PlayDodgeRollAsync(travel, duration);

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
        public void PlayRestraint() => _view.PlayRestraint();

        /// <inheritdoc/>
        public async UniTask PlayRestraintReleaseAsync() {
            await _view.PlayRestraintReleaseAsync();
        }

        /// <inheritdoc/>
        public void SetMoveInput(Vector3 input) => _view.SetMoveInput(input);

        /// <inheritdoc/>
        public void SetAimDirection(Vector3 direction) => _view.SetAimDirection(direction);

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            _view.Bind(_viewModel, scope);
            _view.SequencePlayer.BindSE(_audioManager, scope);
        }
    }
}
