namespace GameFramework.UISystem {
    /// <summary>
    /// Panel の表示中だけ更新される Presenter
    /// </summary>
    public abstract class UIPanelPresenter<TPanel> : UIScreenPresenter<TPanel> where TPanel : UIPanel {
        /// <inheritdoc/>
        public sealed override string ScreenAssetId => string.Empty;
    }
}
