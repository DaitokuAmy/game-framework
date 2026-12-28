using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.UISystem;
using SampleGame.Core;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using SampleGame.Presentation;
using VContainer;
using SampleGame.Game.Core;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 選択した兵科の情報を表示する
    /// </summary>
    public class SortieRoleInformationScreenPresenter : UIScreenPresenter<SortieRoleInformationUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;
        [Inject]
        private IBackdropService _backdrop;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_role_information_screen.prefab";

        /// <inheritdoc/>
        protected override void PreShow(IScope scope) {
            View.ShowRole(ToRoleKey(_sortieUseCase.SelectedRole));
            var weapon = _sortieUseCase.GetEquipment(_sortieUseCase.SelectedRole).Weapon;
            var state = _sortieUseCase.SelectedRole == _sortieUseCase.ConfirmedRole ? "確定済み" : "閲覧中";
            var status = weapon == null ? "装備が無効です" : $"{state}　{weapon.Name}　射程 {weapon.Range} m　装填 {weapon.ReloadDuration:0.#} 秒";
            View.SetSaveState(false, status, weapon != null);
            _backdrop.ShowBehind(View.SortingOrder).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.CloseEvent.Subscribe(_sortieUseCase.Back).RegisterTo(scope);
            View.ConfirmEvent.Subscribe(() => ConfirmAsync(scope.Token).Forget()).RegisterTo(scope);
        }

        /// <summary>
        /// 保存完了を待ち、成功時に一覧へ戻る
        /// </summary>
        /// <param name="token">兵科情報の有効期間</param>
        private async UniTask ConfirmAsync(CancellationToken token) {
            if (_sortieUseCase.Saving) {
                return;
            }
            View.SetSaveState(true, "保存中…", true);
            var outcome = await _sortieUseCase.ConfirmRoleAsync(token);
            if (token.IsCancellationRequested) {
                return;
            }
            if (outcome == SaveOutcome.Succeeded) {
                _sortieUseCase.Back();
                return;
            }
            View.SetSaveState(false, "保存できませんでした。決定で再試行してください", true);
        }

        /// <summary>
        /// 選択した兵科をプロフィールの表示キーに変換する
        /// </summary>
        /// <param name="role">情報を表示する兵科</param>
        private static SortieRoleKey ToRoleKey(SortieRole role) => role switch {
            SortieRole.Ranger => SortieRoleKey.Ranger,
            SortieRole.WingDiver => SortieRoleKey.WingDiver,
            SortieRole.AirRaider => SortieRoleKey.AirRaider,
            SortieRole.Fencer => SortieRoleKey.Fencer,
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
        };
    }
}
