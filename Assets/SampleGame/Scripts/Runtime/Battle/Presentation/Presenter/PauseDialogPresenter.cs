using SampleGame.Presentation;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// バトルのポーズ専用 Prefab を共通のメッセージダイアログとして表示する
    /// </summary>
    internal sealed class PauseDialogPresenter : MessageDialogPresenter {
        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Battle/Prefabs/Screen/pfb_ui_battle_pause_screen.prefab";
    }
}
