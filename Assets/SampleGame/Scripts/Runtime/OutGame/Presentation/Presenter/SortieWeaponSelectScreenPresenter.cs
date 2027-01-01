using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.UISystem;
using SampleGame.Core;
using SampleGame.Game.Core;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 兵科で使える武器の比較と装備確定を進める
    /// </summary>
    public sealed class SortieWeaponSelectScreenPresenter : UIScreenPresenter<SortieWeaponSelectUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;
        [Inject]
        private SortieViewModel _viewModel;

        private EquipmentSnapshot[] _weapons = Array.Empty<EquipmentSnapshot>();
        private EquipmentSnapshot _equipped;
        private int _selectedIndex;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_weapon_select_screen.prefab";

        /// <inheritdoc/>
        protected override void PreShow(IScope scope) {
            _viewModel.CoverRoleSelection(true);
            _viewModel.CoverRoleInformation(true);
            _sortieUseCase.EnterWeaponSelection();
            _equipped = _sortieUseCase.GetEquipment(_sortieUseCase.SelectedRole).Weapon;
            _weapons = _sortieUseCase.GetAvailableWeapons();
            _selectedIndex = Array.FindIndex(_weapons, weapon => weapon.Id == _equipped?.Id);
            if (_selectedIndex < 0 && _weapons.Length > 0) {
                _selectedIndex = 0;
            }
            View.ShowWeapons(GetWeaponNames(), _selectedIndex);
            ShowSelected();
            ShowPreview(scope.Token);
        }

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.WeaponConfirmedEvent.Subscribe(index => ConfirmAsync(index, scope.Token).Forget()).RegisterTo(scope);
            View.WeaponFocusedEvent.Subscribe(index => {
                _selectedIndex = index;
                ShowSelected();
                ShowPreview(scope.Token);
            }).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void PostHide() {
            _viewModel.CoverRoleInformation(false);
            _viewModel.CoverRoleSelection(false);
        }

        /// <summary>
        /// 選択中の武器をキャラクターに持たせてプレビューする
        /// </summary>
        /// <param name="token">武器一覧の有効期間</param>
        private void ShowPreview(CancellationToken token) {
            var weapon = _selectedIndex >= 0 ? _weapons[_selectedIndex] : _equipped;
            _sortieUseCase.ShowWeaponPreviewAsync(weapon, token).Forget();
        }

        /// <summary>
        /// 現在の装備と選択武器の性能を描画する
        /// </summary>
        /// <param name="saving">保存中か</param>
        /// <param name="error">保存エラーの案内</param>
        private void ShowSelected(bool saving = false, string error = null) {
            if (_selectedIndex < 0) {
                View.ShowDetails("装備できる武器がありません", string.Empty, false);
                return;
            }
            var candidate = _weapons[_selectedIndex];
            var details = $"選択中\n{Describe(candidate)}";
            if (_equipped != null && _equipped.Id != candidate.Id) {
                details += $"\n\n現在の装備\n{Describe(_equipped)}";
            }
            View.ShowDetails(details, error ?? (saving ? "保存中…" : string.Empty), saving);
        }

        /// <summary>
        /// 決定した武器の装備を依頼し、保存に失敗したら再試行を案内する
        /// </summary>
        /// <param name="index">決定した武器の行番号</param>
        /// <param name="token">武器一覧の有効期間</param>
        private async UniTask ConfirmAsync(int index, CancellationToken token) {
            if (_sortieUseCase.Saving) {
                return;
            }
            _selectedIndex = index;
            ShowSelected(saving: true);
            var outcome = await _sortieUseCase.ConfirmWeaponAsync(_weapons[index].Id, token);
            if (outcome != SaveOutcome.Succeeded && !token.IsCancellationRequested) {
                ShowSelected(error: "保存できませんでした。もう一度お試しください");
            }
        }

        /// <summary>
        /// 現在装備している武器を明記した行名を作る
        /// </summary>
        private string[] GetWeaponNames() =>
            _weapons.Select(weapon => weapon.Id == _equipped?.Id ? weapon.Name + "  装備中" : weapon.Name).ToArray();

        /// <summary>
        /// 武器種別に合う単位で性能を表示する
        /// </summary>
        /// <param name="weapon">表示する武器</param>
        private static string Describe(EquipmentSnapshot weapon) {
            var performance = weapon.Laser is { } laser
                ? $"容量 {laser.Capacity:0.#} EN  /  秒間ダメージ {laser.DamagePerSecond:0.#}"
                : $"装弾数 {weapon.Magazine} 発  /  一発の威力 {weapon.Power}";
            return $"{weapon.Name}\n{performance}\n射程 {weapon.Range:0.#} m  /  装填 {weapon.ReloadDuration:0.#} 秒";
        }
    }
}
