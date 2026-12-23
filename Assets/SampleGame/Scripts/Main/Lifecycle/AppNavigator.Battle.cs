using Cysharp.Threading.Tasks;
using SampleGame.Application;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// Battle関連のSituationService処理
    /// </summary>
    partial class AppNavigator {
        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToBattleAsync() {
            // var (transition, effects) = GetDefaultTransitionInfo<BattleSessionNode>();
            // await _engine.TransitionTo<BattleHudScreenNode>(transition, effects);
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToBattlePauseAsync() {
            // var (transition, effects) = GetDefaultTransitionInfo<BattleSessionNode>();
            // await _engine.TransitionTo<BattlePauseScreenNode>(transition, effects);
        }
    }
}