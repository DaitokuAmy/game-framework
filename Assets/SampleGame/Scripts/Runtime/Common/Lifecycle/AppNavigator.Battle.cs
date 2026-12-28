using Cysharp.Threading.Tasks;
using GameFramework;
using SampleGame.Application;
using SampleGame.Battle.Lifecycle;
using SampleGame.Core;
using SampleGame.Game.Lifecycle;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.Lifecycle;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// Battle関連のSituationService処理
    /// </summary>
    partial class AppNavigator {
        /// <inheritdoc/>
        async UniTask<BattleEntryResult> IAppNavigator.TransitionToBattleAsync(SortiePlan plan) {
            var (transition, effects) = GetDefaultTransitionInfo(Id.Battle);
            var handle = _engine.TransitionTo<BattleSessionNode>(Id.Battle, node => node.SetPlan(plan), transition: transition, effects: effects);
            await UniTask.WaitUntil(() => handle.IsDone && !_engine.IsTransitioning);
            if (handle.Exception == null && _engine.CurrentNodeId == Id.Battle) {
                return BattleEntryResult.Started;
            }
            if (_engine.GetNodeInParent<GameSessionNode>() == null) {
                return BattleEntryResult.Canceled;
            }
            if (handle.Exception != null) {
                DebugLog.Exception(handle.Exception);
            }
            if (_engine.CurrentNodeId != Id.SortieTop) {
                var (backTransition, backEffects) = GetDefaultTransitionInfo<OutGameSessionNode>();
                var recovery = _engine.TransitionTo<SortieTopScreenNode>(Id.SortieTop, null, transition: backTransition, effects: backEffects);
                await UniTask.WaitUntil(() => recovery.IsDone && !_engine.IsTransitioning);
                if (recovery.Exception != null) {
                    DebugLog.Exception(recovery.Exception);
                }
            }
            var session = _engine.GetNodeInParent<OutGameSessionNode>();
            if (session == null || _engine.CurrentNodeId != Id.SortieTop) {
                await ((IAppNavigator)this).TransitionToTitleTopAsync();
                return BattleEntryResult.RecoveryFailed;
            }
            session.Resolver.Resolve<SessionUseCase>().NotifyBattleLoadFailure();
            return BattleEntryResult.ReturnedToTop;
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToBattlePauseAsync() {
            // var (transition, effects) = GetDefaultTransitionInfo<BattleSessionNode>();
            // await _engine.TransitionTo<BattlePauseScreenNode>(transition, effects);
        }
    }
}
