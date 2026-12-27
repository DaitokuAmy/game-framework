using GameFramework.UISystem;
using GameFramework;
using SampleGame.Core;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 出撃画面ベース用のPresenter
    /// </summary>
    public class SortieBaseScreenPresenter : UIScreenPresenter<SortieBaseUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;
        [Inject]
        private SortieViewModel _viewModel;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_base_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            _viewModel.Role.Subscribe(ShowEquipment).RegisterTo(scope);
            View.ClickedBackButtonEvent.Subscribe(() => _sortieUseCase.Back()).RegisterTo(scope);
        }

        /// <summary>
        /// 兵科の装備と性能を表示する
        /// </summary>
        /// <param name="role">選択した兵科</param>
        private void ShowEquipment(SortieRole role) {
            var (loadout, weapon) = _sortieUseCase.GetEquipment(role);
            View.ShowEquipment(weapon.Name, loadout.Armor, weapon.Magazine, weapon.Power);
        }
    }
}
