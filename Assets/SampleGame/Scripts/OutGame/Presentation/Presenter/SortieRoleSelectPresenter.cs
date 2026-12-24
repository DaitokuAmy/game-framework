using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 決定した兵科の情報画面を開く
    /// </summary>
    public class SortieRoleSelectPresenter : UIScreenPresenter<SortieRoleSelectUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_role_select_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.SetDefaultItemFocus();
            View.SelectedRoleSubject.TakeUntil(scope)
                .Subscribe(role => _sortieUseCase.OpenRoleInformationAsync(role).Forget());
        }
    }
}
