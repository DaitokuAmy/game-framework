using GameFramework.UISystem;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 出撃準備に共通する操作を持たない背景を表示する
    /// </summary>
    public sealed class SortieBackgroundScreenPresenter : UIScreenPresenter<UIScreen> {
        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_background_screen.prefab";
    }
}
