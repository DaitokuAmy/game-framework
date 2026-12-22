using GameFramework.UISystem;
using SampleGame.OutGame.View;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 出撃画面兵科情報用のPresenter
    /// </summary>
    public class SortieRoleInformationPresenter : UIScreenPresenter<SortieRoleInformationUIScreen> {
        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_role_information_screen.prefab";
    }
}