using Cysharp.Threading.Tasks;
using GameFramework.NavigationSystem;
using SampleGame.Application;
using SampleGame.OutGame.Lifecycle;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// OutGame関連のSituationService処理
    /// </summary>
    partial class AppNavigator {
        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieTopAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieTopScreenNode>(Id.SortieTop, null, transition: transition, effects: effects);
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieRoleSelectAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieRoleSelectScreenNode>(Id.SortieRoleSelectTop, null, transition: transition, effects: effects);
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieRoleInformationAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieRoleInformationScreenNode>(Id.SortieRoleInformation, null, transition: transition, effects: effects);
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieMissionSelectAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieMissionSelectScreenNode>(Id.SortieMissionSelect, null, transition: transition, effects: effects);
        }

        /// <inheritdoc/>
        async UniTask IAppNavigator.TransitionToSortieDifficultySelectAsync() {
            var (transition, effects) = GetDefaultTransitionInfo<OutGameSessionNode>();
            await _engine.TransitionTo<SortieDifficultySelectScreenNode>(Id.SortieDifficultySelect, null, transition: transition, effects: effects);
        }

        /// <summary>
        /// OutGameのLifecycle構築
        /// </summary>
        private void SetupOutGameLifecycle(SessionNodeBuilder outGame) {
            outGame.AddScreen<SortieScreenNode>(Id.Sortie, sortie => {
                sortie.AddScreen<SortieTopScreenNode>(Id.SortieTop)
                    .AddScreen<SortieRoleSelectScreenNode>(Id.SortieRoleSelectTop, sortieRoleSelect => {
                        sortieRoleSelect.AddScreen<SortieRoleInformationScreenNode>(Id.SortieRoleInformation);
                    })
                    .AddScreen<SortieMissionSelectScreenNode>(Id.SortieMissionSelect, sortieMissionSelect => {
                        sortieMissionSelect.AddScreen<SortieDifficultySelectScreenNode>(Id.SortieDifficultySelect);
                    });
            });
        }

        /// <summary>
        /// OutGameの出撃Top画面以降の遷移ツリー
        /// </summary>
        /// <param name="sortieTop"></param>
        private void ConnectOutGameSortieTopTreeNode(NavNodeTreeRouterNodeBuilder sortieTop) {
            sortieTop.Connect(Id.SortieRoleSelectTop, sortieRoleSelect => {
                    sortieRoleSelect.Connect(Id.SortieRoleInformation);
                })
                .Connect(Id.SortieMissionSelect, sortieMissionSelect => {
                    sortieMissionSelect.Connect(Id.SortieDifficultySelect, sortieDifficultySelect => {
                        //sortieDifficultySelect.Connect(Id.BattleHud);
                    });
                })
                .SetGlobalShortcut();
        }
    }
}
