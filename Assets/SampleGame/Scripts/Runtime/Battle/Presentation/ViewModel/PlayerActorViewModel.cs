using GameFramework;
using GameFramework.ActorSystem;
using SampleGame.Battle.Application;
using SampleGameEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// プレイヤー Actor の表示状態を保持する
    /// </summary>
    public sealed class PlayerActorViewModel : ActorViewModel, BattleCharacterActorView.IViewModel, IPlayerActorViewModelPort {
        private readonly ObservableProperty<bool> _isAirborne = new(false);
        private readonly ObservableProperty<bool> _isBodyActive = new(false);

        /// <inheritdoc/>
        public IReadOnlyObservableProperty<bool> IsAirborne => _isAirborne;
        /// <inheritdoc/>
        public IReadOnlyObservableProperty<bool> IsBodyActive => _isBodyActive;

        /// <inheritdoc/>
        void IPlayerActorViewModelPort.SetBodyActive(bool active) => _isBodyActive.Value = active;

        /// <inheritdoc/>
        void IPlayerActorViewModelPort.SetAirborne(bool isAirborne) => _isAirborne.Value = isAirborne;
    }
}
