using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using SampleGame.Presentation;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 選択した兵科の情報を表示する
    /// </summary>
    public class SortieRoleInformationPresenter : UIScreenPresenter<SortieRoleInformationUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;
        [Inject]
        private IBackdropService _backdrop;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_role_information_screen.prefab";

        /// <inheritdoc/>
        protected override void PreShow(IScope scope) {
            View.ShowRole(_sortieUseCase.SelectedRole);
            _backdrop.ShowBehind(View.SortingOrder).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.CloseSubject.TakeUntil(scope).Subscribe(_ => _sortieUseCase.Back());
            View.FocusCloseButton(scope);
        }
    }
}
