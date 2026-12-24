using System;
using GameFramework.NavigationSystem;
using GameFramework;

namespace SampleGame.Application {
    /// <summary>
    /// Situation遷移に関するサービスインターフェース
    /// </summary>
    public partial interface IAppNavigator {
        /// <summary>画面遷移が進行中か</summary>
        bool IsTransitioning { get; }

        /// <summary>
        /// 戻る処理
        /// </summary>
        TransitionHandle<INavNode> Back(int depth = 1);

        /// <summary>
        /// 汎用遷移処理
        /// </summary>
        TransitionHandle<INavNode> TransitionTo(int nodeId, bool refresh, Action<ScreenNode> setupAction);
    }
}
