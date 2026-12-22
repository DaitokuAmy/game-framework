using GameFramework.UISystem;
using GameFramework;
using R3;
using SampleGame.Application;
using SampleGame.OutGame.View;
using SampleGame.Presentation;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 出撃画面難易度選択用のPresenter
    /// </summary>
    public class SortieDifficultySelectPresenter : UIScreenPresenter<SortieDifficultySelectUIScreen> {
        [Inject]
        private IAppNavigator _appNavigator;
        [Inject]
        private IBackdropService _backdrop;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_difficulty_select_screen.prefab";

        /// <inheritdoc/>
        protected override void PreShow(IScope scope) {
            _backdrop.ShowBehind(View.SortingOrder).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.SelectedIndexSubject
                .TakeUntil(scope)
                .Subscribe(idx => {
                    switch (idx) {
                        default:
                            _appNavigator.TransitionToBattle();
                            break;
                    }
                });

            View.ClickedCloseButtonSubject
                .TakeUntil(scope)
                .Subscribe(_ => {
                    _appNavigator.Back();
                });
        }
    }
}
