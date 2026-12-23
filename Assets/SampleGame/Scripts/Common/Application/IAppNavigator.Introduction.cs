using Cysharp.Threading.Tasks;
using GameFramework;

namespace SampleGame.Application {
    /// <summary>
    /// IntroductionのSituation遷移に関するサービスインターフェース
    /// </summary>
    partial interface IAppNavigator {
        /// <summary>
        /// タイトルトップへの遷移
        /// </summary>
        UniTask TransitionToTitleTopAsync();
        
        /// <summary>
        /// タイトルオプションへの遷移
        /// </summary>
        UniTask TransitionToTitleOptionAsync();
    }
}
