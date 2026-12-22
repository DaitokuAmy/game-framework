using System;
using GameFramework;
using GameFramework.NavigationSystem;
using SampleGame.Application;
using SampleGame.Presentation;
using SampleGameEngine;
using GameFramework.UISystem;
using UnityEngine;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// アプリ内遷移制御クラス
    /// </summary>
    public partial class AppNavigator : DisposableUpdatable, IAppNavigator {
        private static ITransition OutInTransition => new OutInTransition();
        private static ITransition CrossTransition => new CrossTransition();
        private readonly UIScreenManager _screens;
        private DisposableScope _scope;
        private NavigationEngine _engine;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public AppNavigator(UIScreenManager screens) {
            _screens = screens;
        }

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
            _scope.Dispose();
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
        /// 常駐 UI のロード完了後に使用する遷移効果を作成する
        /// </summary>
        private ITransitionEffect[] CreateLoadingEffects() {
            if (!_screens.TryGetPresenter<MainSessionNode.ResidentPresenter<BlockUIScreen>>(out var blocker) ||
                !_screens.TryGetPresenter<MainSessionNode.ResidentPresenter<UIScreen>>(out _)) {
                return Array.Empty<ITransitionEffect>();
            }

            return new ITransitionEffect[] {
                new BlockTransitionEffect(blocker.ScreenView), new LoadingTransitionEffect(
                    () => _screens.ShowAsync<MainSessionNode.ResidentPresenter<UIScreen>>(),
                    () => _screens.HideAsync<MainSessionNode.ResidentPresenter<UIScreen>>()),
            };
        }

        /// <summary>
        /// デフォルトの遷移情報取得
        /// </summary>
        private (ITransition ITransition, ITransitionEffect[]) GetDefaultTransitionInfo(int nodeId) {
            var transition = CrossTransition;
            var effects = Array.Empty<ITransitionEffect>();

            // SessionNodeに差があるか
            var currentSessionNode = _engine.GetNodeInParent<SessionNode>();
            var nextSessionNode = _engine.GetNodeInParent<SessionNode>(nodeId);
            if (currentSessionNode != nextSessionNode) {
                // OutInTransition, LoadingEffectsにする
                transition = OutInTransition;
                effects = CreateLoadingEffects();
            }

            return (transition, effects);
        }

        /// <summary>
        /// デフォルトの遷移情報取得
        /// </summary>
        private (ITransition ITransition, ITransitionEffect[]) GetDefaultTransitionInfo<TSessionNodeType>()
            where TSessionNodeType : SceneSessionNode {
            var transition = CrossTransition;
            var effects = Array.Empty<ITransitionEffect>();

            // 行き先のSessionNodeを含んでいるか
            var sessionNode = _engine.GetNodeInParent<TSessionNodeType>();
            if (sessionNode == null) {
                // OutInTransition, LoadingEffectsにする
                transition = OutInTransition;
                effects = CreateLoadingEffects();
            }

            return (transition, effects);
        }

        /// <summary>
        /// デフォルトの戻り遷移情報取得
        /// </summary>
        private (ITransition ITransition, ITransitionEffect[]) GetDefaultBackTransitionInfo() {
            var transition = CrossTransition;
            var effects = Array.Empty<ITransitionEffect>();

            // 現在のSessionNodeと戻り先のSessionNodeを比較
            var currentSessionNode = _engine.GetNodeInParent<SceneSessionNode>();
            var backSessionNode = _engine.GetBackNodeInParent<SceneSessionNode>();
            if (currentSessionNode != backSessionNode) {
                // OutInTransition, LoadingEffectsにする
                transition = OutInTransition;
                effects = CreateLoadingEffects();
            }

            return (transition, effects);
        }
    }
}