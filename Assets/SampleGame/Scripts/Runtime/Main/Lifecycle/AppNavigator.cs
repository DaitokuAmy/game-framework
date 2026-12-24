using System;
using GameFramework.NavigationSystem;
using GameFramework;
using SampleGame.Application;
using SampleGame.Lifecycle;
using SampleGame.Main.Presentation;
using VContainer;

using SceneSessionNode = SampleGame.Lifecycle.SceneSessionNode;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// アプリ内遷移制御クラス
    /// </summary>
    public partial class AppNavigator : IAppNavigator {
        private const float LoadingMinEffectHoldSeconds = 3.0f;

        private static ITransition CrossTransition => new CrossTransition();
        private NavigationEngine _engine;

        /// <inheritdoc/>
        bool IAppNavigator.IsTransitioning => _engine?.IsTransitioning ?? false;

        /// <inheritdoc/>
        TransitionHandle<INavNode> IAppNavigator.Back(int depth) {
            var (transition, effects) = GetDefaultBackTransitionInfo();
            return _engine.Back(depth, transition: transition, effects: effects);
        }

        /// <inheritdoc/>
        TransitionHandle<INavNode> IAppNavigator.TransitionTo(int nodeId, bool refresh, Action<ScreenNode> setupAction) {
            var (transition, effects) = refresh
                ? (new OutInTransition(), Array.Empty<ITransitionEffect>())
                : GetDefaultTransitionInfo(nodeId);
            return _engine.TransitionTo(nodeId, setupAction, new NavigationTransitionOptions(refresh), transition, effects);
        }

        /// <summary>
        /// 構築済みのナビゲーションエンジンを設定し、デバッグ機能を初期化
        /// </summary>
        /// <param name="engine">画面遷移に使用するナビゲーションエンジン</param>
        /// <param name="scope">デバッグ機能の寿命を管理するスコープ</param>
        public void Initialize(NavigationEngine engine, IScope scope) {
            _engine = engine;
            SetupDebug(scope);
        }

        /// <summary>
        /// セッション間の遷移と、利用可能な場合はローディング演出を作成する
        /// </summary>
        private (ITransition, ITransitionEffect[]) CreateSessionTransitionInfo() {
            var resolver = _engine.GetNodeInParent<MainSessionNode>()?.Resolver;
            var loadingScreen = resolver?.Resolve<ILoadingScreenService>();
            if (loadingScreen == null || !loadingScreen.IsLoaded) {
                return (new OutInTransition(), Array.Empty<ITransitionEffect>());
            }

            var transition = new OutInTransition(minEffectHoldSeconds: LoadingMinEffectHoldSeconds);
            var effects = new ITransitionEffect[] {
                new LoadingTransitionEffect(loadingScreen),
            };
            return (transition, effects);
        }

        /// <summary>
        /// デフォルトの遷移情報取得
        /// </summary>
        private (ITransition ITransition, ITransitionEffect[]) GetDefaultTransitionInfo(int nodeId) {
            // SessionNodeに差があるか
            var currentSessionNode = _engine.GetNodeInParent<SessionNode>();
            var nextSessionNode = _engine.GetNodeInParent<SessionNode>(nodeId);
            return currentSessionNode != nextSessionNode
                ? CreateSessionTransitionInfo()
                : (CrossTransition, Array.Empty<ITransitionEffect>());
        }

        /// <summary>
        /// デフォルトの遷移情報取得
        /// </summary>
        private (ITransition ITransition, ITransitionEffect[]) GetDefaultTransitionInfo<TSessionNodeType>()
            where TSessionNodeType : SceneSessionNode {
            // 行き先のSessionNodeを含んでいるか
            var sessionNode = _engine.GetNodeInParent<TSessionNodeType>();
            return sessionNode == null
                ? CreateSessionTransitionInfo()
                : (CrossTransition, Array.Empty<ITransitionEffect>());
        }

        /// <summary>
        /// デフォルトの戻り遷移情報取得
        /// </summary>
        private (ITransition ITransition, ITransitionEffect[]) GetDefaultBackTransitionInfo() {
            // 現在のSessionNodeと戻り先のSessionNodeを比較
            var currentSessionNode = _engine.GetNodeInParent<SceneSessionNode>();
            var backSessionNode = _engine.GetBackNodeInParent<SceneSessionNode>();
            return currentSessionNode != backSessionNode
                ? CreateSessionTransitionInfo()
                : (CrossTransition, Array.Empty<ITransitionEffect>());
        }
    }
}
