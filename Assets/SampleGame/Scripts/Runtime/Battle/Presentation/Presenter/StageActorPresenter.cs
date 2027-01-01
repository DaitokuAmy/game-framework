using GameFramework;
using GameFramework.ActorSystem;
using SampleGame.Battle.Application;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// バトルステージの表示を担当するPresenter
    /// </summary>
    public sealed class StageActorPresenter : ActorPresenter, IStageActorViewPort {
        private readonly BattleStageActorView _view;
        private readonly BattleStageActorViewModel _viewModel;

        /// <summary>
        /// ステージの View と表示状態を受け取る
        /// </summary>
        /// <param name="view">ステージ Actor の View</param>
        /// <param name="viewModel">ステージ Actor の表示状態</param>
        public StageActorPresenter(BattleStageActorView view, BattleStageActorViewModel viewModel) {
            _view = view;
            _viewModel = viewModel;
        }

        /// <inheritdoc/>
        public bool TryGetLocatorPose(string key, out Pose pose) => _view.TryGetLocatorPose(key, out pose);

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) => _view.Bind(_viewModel, scope);
    }
}