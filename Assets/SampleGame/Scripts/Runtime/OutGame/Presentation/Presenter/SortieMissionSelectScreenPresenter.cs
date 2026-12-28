using GameFramework;
using GameFramework.UISystem;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// ミッション選択画面の表示状態をバインドし、画面操作を渡す
    /// </summary>
    public class SortieMissionSelectScreenPresenter : UIScreenPresenter<SortieMissionSelectUIScreen> {
        [Inject]
        private ISortieMissionSelectViewModel _viewModel;
        [Inject]
        private SortieUseCase _sortieUseCase;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_mission_select_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            _sortieUseCase.HidePreview();
            View.Bind(_viewModel, scope);
            View.FocusedIndexEvent
                .Subscribe(_sortieUseCase.SelectMission)
                .RegisterTo(scope);
            View.SelectedIndexEvent
                .Subscribe(_sortieUseCase.ConfirmMission)
                .RegisterTo(scope);
        }
    }
}
