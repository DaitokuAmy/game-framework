using GameFramework;
using GameFramework.ActorSystem;
using SampleGame.Battle.Application;
using SampleGameEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 武器 Actor の表示状態を保持する
    /// </summary>
    public sealed class WeaponActorViewModel : ActorViewModel, BattleWeaponActorView.IViewModel, IWeaponActorViewModelPort {
        private readonly ObservableProperty<bool> _isBodyActive = new(false);

        /// <inheritdoc/>
        public IReadOnlyObservableProperty<bool> IsBodyActive => _isBodyActive;

        /// <inheritdoc/>
        void IWeaponActorViewModelPort.SetBodyActive(bool active) => _isBodyActive.Value = active;
    }
}
