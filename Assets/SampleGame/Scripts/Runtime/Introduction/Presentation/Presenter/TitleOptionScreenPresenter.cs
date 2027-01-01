using GameFramework.UISystem;
using GameFramework;
using SampleGame.Introduction.Application;
using SampleGame.Introduction.View;
using VContainer;

namespace SampleGame.Introduction.Presentation {
    /// <summary>
    /// タイトルオプション用のPresenter
    /// </summary>
    public class TitleOptionScreenPresenter : UIScreenPresenter<TitleOptionUIScreen> {
        [Inject]
        private TitleUseCase _titleUseCase;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Introduction/Prefabs/Screen/pfb_ui_introduction_title_option_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.ClickedBackButtonEvent.Subscribe(() => _titleUseCase.Back()).RegisterTo(scope);
        }
    }
}
