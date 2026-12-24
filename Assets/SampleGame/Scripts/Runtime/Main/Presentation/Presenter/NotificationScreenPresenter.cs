using GameFramework.UISystem;
using SampleGame.View;

namespace SampleGame.Main.Presentation {
    /// <summary>
    /// 常駐通知画面の Presenter
    /// </summary>
    public sealed class NotificationScreenPresenter : UIScreenPresenter<NotificationUIScreen> {
        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Resident/Prefabs/Screen/pfb_ui_resident_notification_screen.prefab";
    }
}
