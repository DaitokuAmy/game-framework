using GameFramework;
using GameFramework.ActorSystem;
using SampleGame.Battle.Application;
using SampleGameEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 耐久値と破壊演出を中継機 Actor の表示状態に反映する
    /// </summary>
    public sealed class RelayActorPresenter : ActorPresenter, IRelayActorViewPort {
        private readonly BattleRelayActorView _view;
        private readonly RelayActorViewModel _viewModel;

        /// <summary>
        /// 中継機の View と表示状態を受け取る
        /// </summary>
        /// <param name="view">中継機の View</param>
        /// <param name="viewModel">中継機の表示状態</param>
        public RelayActorPresenter(BattleRelayActorView view, RelayActorViewModel viewModel) {
            _view = view;
            _viewModel = viewModel;
        }

        /// <inheritdoc/>
        public void Present(int integrity) => _viewModel.SetIntegrity(integrity);

        /// <inheritdoc/>
        public void ShowWreck(float progress) => _viewModel.SetWreckProgress(progress);

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) => _view.Bind(_viewModel, scope);
    }
}
