using GameFramework.UISystem;

namespace SampleGame.Main.Presentation {
    /// <summary>
    /// 常駐フェード画面の Presenter
    /// </summary>
    public sealed class FaderScreenPresenter : UIScreenPresenter<FaderUIScreen> {
        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Resident/Prefabs/Screen/pfb_ui_resident_fader_screen.prefab";
    }
}
