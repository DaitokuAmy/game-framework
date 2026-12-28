using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.UISystem;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 出撃画面トップ用のPresenter
    /// </summary>
    public class SortieTopScreenPresenter : UIScreenPresenter<SortieTopUIScreen> {
        [Inject]
        private SortieUseCase _sortieUseCase;
        [Inject]
        private SortieViewModel _viewModel;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_top_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            _viewModel.SetTopPortrait(true);
            View.SetDefaultItemFocus();
            View.SelectedIndexEvent.Subscribe(index => {
                if (_sortieUseCase.Saving) {
                    return;
                }
                switch (index) {
                    case 0:
                        if (_sortieUseCase.Initial) {
                            InitializeAsync(scope.Token).Forget();
                        }
                        else {
                            _sortieUseCase.OpenMissionSelection();
                        }
                        break;
                    case 1:
                        _sortieUseCase.OpenRoleSelection();
                        break;
                    case 2:
                        _sortieUseCase.ShowRecords();
                        break;
                    case 3:
                        _sortieUseCase.ShowControls();
                        break;
                    case 4:
                        _sortieUseCase.Back();
                        break;
                }
            }).RegisterTo(scope);
            InitializeAsync(scope.Token).Forget();
        }

        /// <inheritdoc/>
        protected override void Deactivate() => _viewModel.SetTopPortrait(false);

        /// <summary>
        /// 操作購読後に初期保存を開始し、現在の画面にだけ結果を反映する
        /// </summary>
        /// <param name="token">トップ画面の有効期間</param>
        private async UniTask InitializeAsync(CancellationToken token) {
            if (_sortieUseCase.Initial) {
                View.SetSaveState(true, false, false);
                await _sortieUseCase.ConfirmRoleAsync(token);
            }
            if (token.IsCancellationRequested) {
                return;
            }
            View.SetSaveState(false, _sortieUseCase.Initial, _sortieUseCase.ConfirmedRole.HasValue);
            View.TryFocusDefault();
            if (_sortieUseCase.ConfirmedRole is { } role) {
                var rendered = await _sortieUseCase.ShowPreviewAsync(role, SortieCameraShot.Top, token);
                if (!token.IsCancellationRequested) {
                    _viewModel.SetTopPortrait(!rendered);
                }
            }
        }
    }
}
