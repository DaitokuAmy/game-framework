using GameFramework;
using GameFramework.UISystem;
using SampleGame.Battle.View;
using VContainer;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 防衛戦の画面と HUD の表示値を接続する
    /// </summary>
    public sealed class HudScreenPresenter : UIScreenPresenter<HudUIScreen> {
        [Inject]
        private IHudViewModel _viewModel;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Battle/Prefabs/Screen/pfb_ui_battle_hud_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) => View.Bind(_viewModel, scope);
    }
}
