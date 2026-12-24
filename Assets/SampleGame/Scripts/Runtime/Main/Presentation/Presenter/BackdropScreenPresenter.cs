using System;
using GameFramework.UISystem;
using SampleGameEngine;

namespace SampleGame.Main.Presentation {
    /// <summary>
    /// 常駐暗幕の Presenter
    /// </summary>
    public sealed class BackdropScreenPresenter : UIScreenPresenter<BackdropUIScreen> {
        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Resident/Prefabs/Screen/pfb_ui_resident_backdrop_screen.prefab";

        /// <summary>
        /// 指定された描画順で暗幕の表示を要求する
        /// </summary>
        /// <param name="getSortingOrder">暗幕の描画順を取得する処理</param>
        /// <returns>破棄すると表示要求を解除するハンドル</returns>
        public IDisposable Show(Func<int> getSortingOrder) => View.Show(getSortingOrder);
    }
}
