using Cysharp.Threading.Tasks;
using GameFramework.NavigationSystem;
using SampleGame.Application;
using SampleGame.Introduction.Lifecycle;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// Introduction関連のSituationService処理
    /// </summary>
    partial class AppNavigator {
        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToTitleTopAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<IntroductionSessionNode>();
            await _engine.TransitionTo<TitleTopScreenNode>(Id.TitleTop, null, transition: transition, effects: effects);
        }
        
        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToTitleOptionAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<IntroductionSessionNode>();
            await _engine.TransitionTo<TitleOptionScreenNode>(Id.TitleOption, null, transition: transition, effects: effects);
        }
    }
}
