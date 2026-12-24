using GameFramework.UISystem;
using GameFramework;
using R3;
using SampleGame.Introduction.Application;
using SampleGame.Introduction.View;
using VContainer;

namespace SampleGame.Introduction.Presentation {
    /// <summary>
    /// タイトルオプション用のPresenter
    /// </summary>
    public class TitleOptionPresenter : UIScreenPresenter<TitleOptionUIScreen> {
        [Inject]
        private TitleUseCase _titleUseCase;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Introduction/Prefabs/Screen/pfb_ui_introduction_title_option_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.ClickedBackButtonSubject
                .TakeUntil(scope)
                .Subscribe(_ => {
                    _titleUseCase.Back();
                });
        }
    }
}