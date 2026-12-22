using GameFramework;
using GameFramework.UISystem;
using SampleGame.Application;
using R3;
using VContainer;

namespace SampleGame.Presentation.OutGame {
    /// <summary>
    /// 出撃画面ベース用のPresenter
    /// </summary>
    public class SortieBasePresenter : UIScreenPresenter<SortieBaseUIScreen> {
        [Inject]
        private IAppNavigator _appNavigator;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_base_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.ClickedBackButtonSubject
                .TakeUntil(scope)
                .Subscribe(_ => {
                    _appNavigator.Back();
                });
        }
    }
}