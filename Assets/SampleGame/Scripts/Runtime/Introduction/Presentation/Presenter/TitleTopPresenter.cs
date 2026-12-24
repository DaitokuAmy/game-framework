using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using GameFramework;
using R3;
using SampleGame.Introduction.Application;
using SampleGame.Introduction.View;
using VContainer;

namespace SampleGame.Introduction.Presentation {
    /// <summary>
    /// タイトルトップ用のPresenter
    /// </summary>
    public class TitleTopPresenter : UIScreenPresenter<TitleTopUIScreen> {
        [Inject]
        private TitleUseCase _titleUseCase;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Introduction/Prefabs/Screen/pfb_ui_introduction_title_top_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.ClickedStartButtonSubject
                .TakeUntil(scope)
                .Subscribe(_ => {
                    _titleUseCase.StartGameAsync().Forget();
                });
            View.ClickedOptionButtonSubject
                .TakeUntil(scope)
                .Subscribe(_ => {
                    _titleUseCase.OpenOptionsAsync().Forget();
                });
        }
    }
}