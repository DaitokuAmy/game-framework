using Cysharp.Threading.Tasks;
using SampleGame.Core;

namespace SampleGame.Application {
    /// <summary>
    /// BattleのSituation遷移に関するサービスインターフェース
    /// </summary>
    partial interface IAppNavigator {
        /// <summary>
        /// バトルへの遷移
        /// </summary>
        /// <param name="plan">確定した出撃条件</param>
        UniTask<BattleEntryResult> TransitionToBattleAsync(SortiePlan plan);
        
        /// <summary>
        /// バトル中ポーズへの遷移
        /// </summary>
        UniTask TransitionToBattlePauseAsync();
    }
}
