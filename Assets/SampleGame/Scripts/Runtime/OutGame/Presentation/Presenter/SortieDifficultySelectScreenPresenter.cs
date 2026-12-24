using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using GameFramework;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using SampleGame.Presentation;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 出撃画面難易度選択用のPresenter
    /// </summary>
    public class SortieDifficultySelectScreenPresenter : UIScreenPresenter<SortieDifficultySelectUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;
        [Inject]
        private IBackdropService _backdrop;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_difficulty_select_screen.prefab";

        /// <inheritdoc/>
        protected override void PreShow(IScope scope) {
            _backdrop.ShowBehind(View.SortingOrder).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.SetDefaultItemFocus();
            View.SelectedIndexEvent.Subscribe(_ => _sortieUseCase.ConfirmDepartureAsync(scope.Token).Forget()).RegisterTo(scope);

            View.ClickedCloseButtonEvent.Subscribe(() => _sortieUseCase.Back()).RegisterTo(scope);
        }
    }
}
