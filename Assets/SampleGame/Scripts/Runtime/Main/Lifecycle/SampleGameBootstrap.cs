using System.Collections;
using GameFramework.BootSystem;
using GameFramework.NavigationSystem;
using GameFramework;
using SampleGame.Application;
using SampleGame.Battle.Lifecycle;
using SampleGame.Game.Lifecycle;
using SampleGame.Introduction.Lifecycle;
using SampleGame.OutGame.Lifecycle;
using SampleGameEngine;
using UnityEngine.AddressableAssets;
using UnityEngine;
using VContainer;

namespace SampleGame.Main.Lifecycle {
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
        protected override void OnDestroy() {
            CleanupDebug();
            base.OnDestroy();
        }

        /// <inheritdoc/>
        protected override void ConfigureGlobalServices(IContainerBuilder builder) {
            builder.Register<AppNavigator>(Lifetime.Singleton).AsSelf().As<IAppNavigator>();
        }

        /// <inheritdoc/>
        protected override IEnumerator PrepareForStartRoutine(object[] customArguments) {
            GlobalResolver.Resolve<AppNavigator>().Initialize(Navigation, GlobalScope);
            LayeredTime.DefaultProvider = new UnityDeltaTimeProvider();

            yield return Addressables.InitializeAsync();

            SetupDebug();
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