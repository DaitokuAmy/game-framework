using GameFramework;
using GameFramework.UISystem;
using SampleGame.Application;
using R3;
using SampleGame.Presentation.Introduction;
using VContainer;

namespace SampleGame.Presentation.OutGame {
    /// <summary>
    /// タイトルトップ用のPresenter
    /// </summary>
    public class TitleTopPresenter : UIScreenPresenter<TitleTopUIScreen> {
        [Inject]
        private IAppNavigator _appNavigator;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Introduction/Prefabs/Screen/pfb_ui_introduction_title_top_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.ClickedStartButtonSubject
                .TakeUntil(scope)
                .Subscribe(_ => {
                    _appNavigator.TransitionToSortieTop();
                });
            View.ClickedOptionButtonSubject
                .TakeUntil(scope)
                .Subscribe(_ => {
                    _appNavigator.TransitionToTitleOption();
                });
            View.ClickedModelViewerButtonSubject
                .TakeUntil(scope)
                .Subscribe(_ => {
                    _appNavigator.TransitionToModelViewer();
                });
        }
    }
}