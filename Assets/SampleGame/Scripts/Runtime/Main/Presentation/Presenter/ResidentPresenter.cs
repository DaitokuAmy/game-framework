using GameFramework.UISystem;

namespace SampleGame.Main.Presentation {
    /// <summary>
    /// 常駐 Screen を View の型ごとに識別する Presenter
    /// </summary>
    /// <typeparam name="TScreen">常駐 Screen の View 型</typeparam>
    public sealed class ResidentPresenter<TScreen> : UIScreenPresenter<TScreen> where TScreen : UIScreen {
        /// <summary>常駐 Screen Prefab の格納先</summary>
        private const string ScreenPrefabFolder = "Assets/SampleGame/UI/Resident/Prefabs/Screen";

        /// <inheritdoc/>
        public override string ScreenAssetId { get; }
        /// <summary>Presenter に紐づく常駐 View</summary>
        public TScreen ScreenView => View;

        /// <summary>
        /// 指定された Screen Prefab を参照する
        /// </summary>
        /// <param name="prefabName">常駐 Screen Prefab のファイル名</param>
        public ResidentPresenter(string prefabName) {
            ScreenAssetId = $"{ScreenPrefabFolder}/{prefabName}.prefab";
        }
    }
}
