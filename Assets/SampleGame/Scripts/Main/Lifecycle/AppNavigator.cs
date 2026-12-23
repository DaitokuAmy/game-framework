using System;
using GameFramework.NavigationSystem;
using GameFramework;
using SampleGame.Application;
using SampleGame.Game.Lifecycle;
using SampleGame.Introduction.Lifecycle;
using SampleGame.Lifecycle;
using SampleGame.OutGame.Lifecycle;
using SampleGame.Main.Presentation;
using SampleGameEngine;
using UnityEngine;
using VContainer;

using SceneSessionNode = SampleGame.Lifecycle.SceneSessionNode;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// アプリ内遷移制御クラス
    /// </summary>
    public partial class AppNavigator : DisposableUpdatable, IAppNavigator {
        private const float LoadingMinEffectHoldSeconds = 3.0f;

        private static ITransition CrossTransition => new CrossTransition();
        [Inject]
        private ILoadingScreenService _loadingScreen;

        private DisposableScope _scope;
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
            var (transition, effects) = GetDefaultTransitionInfo(nodeId);
            return _engine.TransitionTo(nodeId, setupAction, new NavigationTransitionOptions(refresh), transition, effects);
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            _scope?.Dispose();
        }

        /// <inheritdoc/>
        protected override void UpdateInternal() {
            _engine?.Tick();
        }

        /// <summary>
        /// 初期化処理
        /// </summary>
        public void Initialize(IObjectResolver globalResolver) {
            if (_scope?.Disposed ?? false) {
                Debug.LogError("SituationService is disposed");
                return;
            }

            _scope = new DisposableScope();
            _engine = NavigationEngineBuilder.Create()
                .SetRoot<MainSessionNode>(Id.Root, root => {
                    root
                        .AddSession<IntroductionSessionNode>(Id.Introduction, SetupIntroductionLifecycle)
                        .AddSession<GameSessionNode>(Id.Game, game => {
                            game.AddSession<OutGameSessionNode>(Id.OutGame, SetupOutGameLifecycle);
                            //.AddSession<BattleSessionNode>(Id.Battle, SetupBattleLifecycle);
                        });
                })
                .SetRouter(NavNodeTreeRouterBuilder.Create()
                    .AddRoot(Id.TitleTop, ConnectIntroductionTitleTopTreeNode)
                    .Build())
                .Build(globalResolver)
                .RegisterTo(_scope);

            SetupDebug(_scope);
        }

        /// <summary>
        /// セッション間の遷移と、利用可能な場合はローディング演出を作成する
        /// </summary>
        private (ITransition, ITransitionEffect[]) CreateSessionTransitionInfo() {
            if (!_loadingScreen.IsLoaded) {
                return (new OutInTransition(), Array.Empty<ITransitionEffect>());
            }

            var transition = new OutInTransition(minEffectHoldSeconds: LoadingMinEffectHoldSeconds);
            var effects = new ITransitionEffect[] {
                new LoadingTransitionEffect(_loadingScreen),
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
