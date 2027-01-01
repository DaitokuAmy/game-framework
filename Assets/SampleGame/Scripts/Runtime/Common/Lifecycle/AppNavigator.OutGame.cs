using Cysharp.Threading.Tasks;
using GameFramework.NavigationSystem;
using SampleGame.Application;
using SampleGame.OutGame.Lifecycle;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// OutGame関連のSituationService処理
    /// </summary>
    partial class AppNavigator {
        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieTopAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieTopScreenNode>(Id.SortieTop, null, transition: transition, effects: effects);
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieRoleSelectAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieRoleSelectScreenNode>(Id.SortieRoleSelectTop, null, transition: transition, effects: effects);
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieRoleInformationAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieRoleInformationScreenNode>(Id.SortieRoleInformation, null, transition: transition, effects: effects);
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieWeaponSelectAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieWeaponSelectScreenNode>(Id.SortieWeaponSelect, null, transition: transition, effects: effects);
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieMissionSelectAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieMissionSelectScreenNode>(Id.SortieMissionSelect, null, transition: transition, effects: effects);
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieDifficultySelectAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieDifficultySelectScreenNode>(Id.SortieDifficultySelect, null, transition: transition, effects: effects);
        }
    }
}
