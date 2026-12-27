using Cysharp.Threading.Tasks;
using GameFramework;
using SampleGame.Application;
using SampleGame.Battle.Lifecycle;
using SampleGame.OutGame.DomainService;
using SampleGame.OutGame.Lifecycle;
using VContainer;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// Battle関連のSituationService処理
    /// </summary>
    partial class AppNavigator {
        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToBattleAsync(string missionId) {
            var (transition, effects) = GetDefaultTransitionInfo(Id.Battle);
            var handle = _engine.TransitionTo<BattleSessionNode>(Id.Battle, node => node.SetMissionId(missionId), transition: transition, effects: effects);
            await UniTask.WaitUntil(() => handle.IsDone);
            if (handle.Exception != null) {
                DebugLog.Exception(handle.Exception);
                if (!_engine.IsTransitioning && _engine.CurrentNodeId == Id.SortieDifficultySelect) {
                    _engine.GetNodeInParent<OutGameSessionNode>()?.Resolver.Resolve<SortieDomainService>().SelectMission(missionId);
                }
            }
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToBattlePauseAsync() {
            // var (transition, effects) = GetDefaultTransitionInfo<BattleSessionNode>();
            // await _engine.TransitionTo<BattlePauseScreenNode>(transition, effects);
        }
    }
}