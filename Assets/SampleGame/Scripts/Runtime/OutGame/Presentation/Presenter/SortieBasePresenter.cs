using GameFramework.UISystem;
using GameFramework;
using R3;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 出撃画面ベース用のPresenter
    /// </summary>
    public class SortieBasePresenter : UIScreenPresenter<SortieBaseUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_base_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.ClickedBackButtonSubject
                .TakeUntil(scope)
                .Subscribe(_ => {
                    _sortieUseCase.Back();
                });
        }
    }
}