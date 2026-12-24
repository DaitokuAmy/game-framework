using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using GameFramework;
using R3;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 出撃画面トップ用のPresenter
    /// </summary>
    public class SortieTopPresenter : UIScreenPresenter<SortieTopUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_top_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            View.SetDefaultItemFocus();
            View.SelectedIndexSubject
                .TakeUntil(scope)
                .Subscribe(idx => {
                    switch (idx) {
                        case 0:
                            _sortieUseCase.OpenMissionSelectionAsync().Forget();
                            break;
                        case 1:
                            _sortieUseCase.OpenRoleSelectionAsync().Forget();
                            break;
                    }
                });
        }
    }
}
