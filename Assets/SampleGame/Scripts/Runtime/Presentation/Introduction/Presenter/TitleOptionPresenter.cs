using GameFramework;
using GameFramework.UISystem;
using SampleGame.Application;
using R3;
using SampleGame.Presentation.Introduction;
using VContainer;

namespace SampleGame.Presentation.OutGame {
    /// <summary>
    /// タイトルオプション用のPresenter
    /// </summary>
    public class TitleOptionPresenter : UIScreenPresenter<TitleOptionUIScreen> {
        [Inject]
        private IAppNavigator _appNavigator;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Introduction/Prefabs/Screen/pfb_ui_introduction_title_option_screen.prefab";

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