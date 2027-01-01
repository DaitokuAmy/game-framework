using GameFramework.UISystem;

namespace SampleGame.Main.Presentation {
    /// <summary>
    /// 常駐ローディング画面の Presenter
    /// </summary>
    public sealed class LoadingScreenPresenter : UIScreenPresenter<UIScreen> {
        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Resident/Prefabs/Screen/pfb_ui_resident_loading_screen.prefab";
    }
}
