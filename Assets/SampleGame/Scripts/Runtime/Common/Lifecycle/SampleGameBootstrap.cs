using System;
using System.Collections;
using GameFramework.BootSystem;
using GameFramework.NavigationSystem;
using GameFramework;
using SampleGame.Application;
using SampleGame.Battle.Application;
using SampleGame.Battle.Lifecycle;
using SampleGame.Game.Lifecycle;
using SampleGame.Introduction.Lifecycle;
using SampleGame.Main.Lifecycle;
using SampleGame.OutGame.Lifecycle;
using SampleGameEngine;
using UnityEngine.AddressableAssets;
using UnityEngine;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// SampleGame の起動とリブートを管理する
    /// </summary>
    [DefaultExecutionOrder(-1)]
    public partial class SampleGameBootstrap : BootstrapBase {
        /// <inheritdoc/>
        protected override int DefaultNodeId => AppNavigator.Id.TitleTop;
        /// <inheritdoc/>
        protected override int NavigationUpdateOrder => (int)UpdateOrder.Controller;

        /// <inheritdoc/>
        protected override void ConfigureGlobalServices(IContainerBuilder builder) {
            builder.Register<AppNavigator>(Lifetime.Singleton).AsSelf().As<IAppNavigator>();
        }

        /// <inheritdoc/>
        protected override IEnumerator PrepareForStartRoutine(object[] customArguments) {
            LayeredTime.DefaultProvider = new UnityDeltaTimeProvider();

            yield return Addressables.InitializeAsync();

            GlobalResolver.Resolve<AppNavigator>().Initialize(Navigation);
        }

        /// <inheritdoc/>
        protected override void ConfigureNavigation(NavigationEngineBuilder builder) {
            builder.SetRoot<MainSessionNode>(AppNavigator.Id.Root, main => {
                main.AddSession<IntroductionSessionNode>(AppNavigator.Id.Introduction, introduction => {
                    introduction.AddScreen<TitleBaseScreenNode>(AppNavigator.Id.TitleBase, title => {
                        title.AddScreen<TitleTopScreenNode>(AppNavigator.Id.TitleTop)
                            .AddScreen<TitleOptionScreenNode>(AppNavigator.Id.TitleOption);
                    });
                });
                main.AddSession<GameSessionNode>(AppNavigator.Id.Game, game => {
                    game.AddSession<OutGameSessionNode>(AppNavigator.Id.OutGame, outGame => {
                        outGame.AddScreen<SortieScreenNode>(AppNavigator.Id.Sortie, sortie => {
                            sortie.AddScreen<SortieTopScreenNode>(AppNavigator.Id.SortieTop)
                                .AddScreen<SortieRoleSelectScreenNode>(AppNavigator.Id.SortieRoleSelectTop, roleSelect => {
                                    roleSelect.AddScreen<SortieRoleInformationScreenNode>(AppNavigator.Id.SortieRoleInformation);
                                })
                                .AddScreen<SortieMissionSelectScreenNode>(AppNavigator.Id.SortieMissionSelect, missionSelect => {
                                    missionSelect.AddScreen<SortieDifficultySelectScreenNode>(AppNavigator.Id.SortieDifficultySelect);
                                });
                        });
                    });
                    game.AddSession<BattleSessionNode>(AppNavigator.Id.Battle);
                });
            });

            builder.SetRouter(BuildRouter());
        }

        /// <inheritdoc/>
        protected override TransitionHandle<INavNode> TransitionToStartNode(int nodeId,
            Action<GameFramework.NavigationSystem.ScreenNode> setupAction, object[] customArguments) {
            if (nodeId == AppNavigator.Id.Battle && customArguments.Length == 1 && customArguments[0] is BattleDirectPlayDto directPlay) {
                return Navigation.TransitionTo<BattleSessionNode>(nodeId, node => node.SetDirectPlay(directPlay));
            }

            return base.TransitionToStartNode(nodeId, setupAction, customArguments);
        }

        /// <summary>
        /// タイトル画面を起点とする遷移ルーターを構築
        /// </summary>
        private NavNodeTreeRouter BuildRouter() {
            return NavNodeTreeRouterBuilder.Create()
                .AddRoot(AppNavigator.Id.TitleTop, titleTop => {
                    titleTop.Connect(AppNavigator.Id.TitleOption)
                        .Connect(AppNavigator.Id.SortieTop, sortieTop => {
                            sortieTop.Connect(AppNavigator.Id.SortieRoleSelectTop, roleSelect => {
                                    roleSelect.Connect(AppNavigator.Id.SortieRoleInformation);
                                })
                                .Connect(AppNavigator.Id.SortieMissionSelect, missionSelect => {
                                    missionSelect.Connect(AppNavigator.Id.SortieDifficultySelect, difficultySelect => {
                                        difficultySelect.Connect(AppNavigator.Id.Battle);
                                    });
                                })
                                .SetGlobalShortcut();
                        })
                        .SetGlobalShortcut();
                })
                .Build();
        }
    }
}