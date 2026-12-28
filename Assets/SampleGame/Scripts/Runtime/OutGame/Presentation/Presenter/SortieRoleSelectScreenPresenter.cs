using System;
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

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_role_select_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            _viewModel.Role.Subscribe(_ => View.SetConfirmedRole(_sortieUseCase.ConfirmedRole.HasValue
                ? _sortieUseCase.ConfirmedRole == SortieRole.Ranger ? SortieRoleKey.Ranger : SortieRoleKey.WingDiver
                : null)).RegisterTo(scope);
            View.SelectedRoleEvent.Subscribe(key => _sortieUseCase.SelectRole(ToRole(key))).RegisterTo(scope);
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
