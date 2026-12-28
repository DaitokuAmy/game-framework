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
            _viewModel.RoleInformationCovered.Subscribe(covered => View.SetEquipmentSummaryVisible(!covered)).RegisterTo(scope);
            _viewModel.TopPortrait.Subscribe(visible => {
                View.SetCharacterFallback(visible);
                ShowEquipment(_viewModel.Role.Value);
            }).RegisterTo(scope);
            _viewModel.Role.Subscribe(ShowEquipment).RegisterTo(scope);
            View.ClickedBackButtonEvent.Subscribe(() => _sortieUseCase.Back()).RegisterTo(scope);
        }

        /// <summary>
        /// 兵科の装備と性能を表示する
        /// </summary>
        /// <param name="role">選択した兵科</param>
        private void ShowEquipment(SortieRole? role) {
            if (!role.HasValue) {
                View.ShowEquipment(null, _sortieUseCase.Initial ? "未確定" : "装備無効", 0, "出撃不可", string.Empty);
                return;
            }
            var equipment = _sortieUseCase.GetEquipment(role.Value);
            var loadout = equipment.Loadout;
            var weapon = equipment.Weapon;
            var laser = weapon?.Laser;
            if (weapon == null) {
                View.ShowEquipment(null, "装備無効", loadout.Armor, "出撃不可", "兵科を変更してください");
                return;
            }
            var capacity = laser.HasValue ? $"容量　{laser.Value.Capacity:0.#} EN" : $"装弾数　{weapon.Magazine} 発";
            var power = laser.HasValue ? $"秒間威力　{laser.Value.DamagePerSecond:0.#}" : $"威力　{weapon.Power} / 発";
            var key = role == SortieRole.Ranger ? SortieRoleKey.Ranger : SortieRoleKey.WingDiver;
            View.ShowEquipment(key, weapon.Name, loadout.Armor, capacity, power);
        }
    }
}
