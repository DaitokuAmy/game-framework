using Cysharp.Threading.Tasks;

namespace SampleGame.Application {
    /// <summary>
    /// BattleのSituation遷移に関するサービスインターフェース
    /// </summary>
    partial interface IAppNavigator {
        /// <summary>
        /// バトルへの遷移
        /// </summary>
        /// <param name="missionId">出撃先として確定したミッション ID</param>
        UniTask TransitionToBattleAsync(string missionId);
        
        /// <summary>
        /// バトル中ポーズへの遷移
        /// </summary>
        UniTask TransitionToBattlePauseAsync();
    }
}
