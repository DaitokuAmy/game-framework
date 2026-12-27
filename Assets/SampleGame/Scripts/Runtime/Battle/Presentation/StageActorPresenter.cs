using System;
using GameFramework.ActorSystem;
using SampleGame.Battle.Application;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// バトルステージの表示を担当するPresenter
    /// </summary>
    public sealed class StageActorPresenter : IStageActorPresenter, IActorPresenter {
        /// <inheritdoc/>
        void IActorLifecycle.Activate() {
        }

        /// <inheritdoc/>
        void IActorLifecycle.Deactivate() {
        }

        /// <inheritdoc/>
        void IActorPresenter.Tick(float deltaTime) {
        }

        /// <inheritdoc/>
        void IActorPresenter.LateTick(float deltaTime) {
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() {
        }
    }
}