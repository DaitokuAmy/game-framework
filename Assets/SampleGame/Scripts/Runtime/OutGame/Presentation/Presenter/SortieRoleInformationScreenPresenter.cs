using System;
using GameFramework;
using GameFramework.UISystem;
using SampleGame.Core;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using SampleGame.Presentation;
using VContainer;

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
            _backdrop.ShowBehind(View.SortingOrder).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.CloseEvent.Subscribe(_sortieUseCase.Back).RegisterTo(scope);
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
