using GameFramework;
using GameFramework.UISystem;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 出撃画面トップ用のPresenter
    /// </summary>
    public class SortieTopScreenPresenter : UIScreenPresenter<SortieTopUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_top_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.SetDefaultItemFocus();
            View.SelectedIndexEvent.Subscribe(index => {
                switch (index) {
                    case 0:
                        _sortieUseCase.OpenMissionSelection();
                        break;
                    case 1:
                        _sortieUseCase.OpenRoleSelection();
                        break;
                    case 2:
                        _sortieUseCase.ShowRecords();
                        break;
                    case 3:
                        _sortieUseCase.ShowControls();
                        break;
                    case 4:
                        _sortieUseCase.Back();
                        break;
                }
            }).RegisterTo(scope);
        }
    }
}
