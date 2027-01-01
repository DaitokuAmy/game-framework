using GameFramework;
using GameFramework.UISystem;

namespace SampleGame.Introduction.Presentation {
    /// <summary>
    /// タイトル画面の共通背景を表示する
    /// </summary>
    public class TitleBaseScreenPresenter : UIScreenPresenter<UIScreen> {
        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Introduction/Prefabs/Screen/pfb_ui_introduction_title_base_screen.prefab";

        /// <inheritdoc/>
        protected override void PreShow(IScope scope) => View.transform.SetAsFirstSibling();
    }
}
