using GameFramework;
using GameFramework.UISystem;
using SampleGame.Application;
using VContainer;
using R3;

namespace SampleGame.Presentation.OutGame {
    /// <summary>
    /// 出撃画面ミッション選択用のPresenter
    /// </summary>
    public class SortieMissionSelectPresenter : UIScreenPresenter<SortieMissionSelectUIScreen> {
        [Inject]
        private IAppNavigator _appNavigator;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_mission_select_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.SelectedIndexSubject
                .TakeUntil(scope)
                .Subscribe(idx => {
                    switch (idx) {
                        default:
                            _appNavigator.TransitionToSortieDifficultySelect();
                            break;
                    }
                });
        }
    }
}