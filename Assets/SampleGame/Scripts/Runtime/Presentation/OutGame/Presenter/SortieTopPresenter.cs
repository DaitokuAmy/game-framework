using GameFramework;
using GameFramework.UISystem;
using SampleGame.Application;
using R3;
using VContainer;

namespace SampleGame.Presentation.OutGame {
    /// <summary>
    /// 出撃画面トップ用のPresenter
    /// </summary>
    public class SortieTopPresenter : UIScreenPresenter<SortieTopUIScreen> {
        [Inject]
        private IAppNavigator _appNavigator;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_top_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.SelectedIndexSubject
                .TakeUntil(scope)
                .Subscribe(idx => {
                    switch (idx) {
                        case 0:
                            _appNavigator.TransitionToSortieMissionSelect();
                            break;
                        case 1:
                            _appNavigator.TransitionToSortieRoleSelect();
                            break;
                    }
                });
        }
    }
}