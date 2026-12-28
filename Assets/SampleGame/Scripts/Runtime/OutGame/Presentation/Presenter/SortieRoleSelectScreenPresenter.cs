using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.UISystem;
using SampleGame.Core;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 決定した兵科の情報画面を開く
    /// </summary>
    public class SortieRoleSelectScreenPresenter : UIScreenPresenter<SortieRoleSelectUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;
        [Inject]
        private SortieViewModel _viewModel;

        private int _previewVersion;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_role_select_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.PreviewRoleEvent.Subscribe(key => {
                if (!_viewModel.RoleSelectionCovered.Value) {
                    ShowPreviewAsync(key, scope.Token).Forget();
                }
            }).RegisterTo(scope);
            _viewModel.RoleSelectionCovered.Subscribe(covered => {
                View.SetPanelInput(!covered);
                if (covered) {
                    View.SetCharacterFallback(false);
                }
                if (!covered && View.HasPreview) {
                    View.RestorePreview();
                }
            }).RegisterTo(scope);
            _viewModel.Role.Subscribe(_ => View.SetConfirmedRole(_sortieUseCase.ConfirmedRole.HasValue
                ? _sortieUseCase.ConfirmedRole == SortieRole.Ranger ? SortieRoleKey.Ranger : SortieRoleKey.WingDiver
                : null)).RegisterTo(scope);
            View.SelectedRoleEvent.Subscribe(key => _sortieUseCase.SelectRole(ToRole(key))).RegisterTo(scope);
        }

        /// <summary>
        /// 現在の候補に一致する場合だけ静止画を切り替える
        /// </summary>
        /// <param name="role">閲覧中の兵科</param>
        /// <param name="token">一覧画面の有効期間</param>
        private async UniTaskVoid ShowPreviewAsync(SortieRoleKey role, CancellationToken token) {
            if (token.IsCancellationRequested) {
                return;
            }
            var version = ++_previewVersion;
            var selectedRole = ToRole(role);
            var weapon = _sortieUseCase.FindEquipment(selectedRole)?.Weapon;
            var description = selectedRole switch {
                SortieRole.Ranger => "マシンガンを連射しながら敵を撃ち分ける",
                SortieRole.WingDiver => "レーザーを照射し、同じ敵を狙い続けてダメージを与える",
                _ => string.Empty
            };
            View.SetPreviewDescription($"{description}\n装備　{weapon?.Name ?? "装備無効"}");
            var rendered = await _sortieUseCase.ShowPreviewAsync(selectedRole, SortieCameraShot.RoleSelection, token);
            if (!token.IsCancellationRequested && version == _previewVersion) {
                View.SetCharacterFallback(!rendered);
            }
        }

        /// <summary>
        /// 選択したボタンの表示キーを兵科に変換する
        /// </summary>
        /// <param name="key">選択した表示キー</param>
        private static SortieRole ToRole(SortieRoleKey key) => key switch {
            SortieRoleKey.Ranger => SortieRole.Ranger,
            SortieRoleKey.WingDiver => SortieRole.WingDiver,
            SortieRoleKey.AirRaider => SortieRole.AirRaider,
            SortieRoleKey.Fencer => SortieRole.Fencer,
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
        };
    }
}
