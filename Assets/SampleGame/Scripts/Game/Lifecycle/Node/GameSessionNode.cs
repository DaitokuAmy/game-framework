using System.Collections;
using GameFramework.NavigationSystem;
using GameFramework;
using SampleGame.Application;
using SampleGame.Lifecycle;
using VContainer;

namespace SampleGame.Game.Lifecycle {
    /// <summary>
    /// ゲームプレイ中の共通セッション
    /// </summary>
    public class GameSessionNode : SessionNode {
        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) {
            base.Configure(builder);
            builder.Register<IDialogNavigator, DialogNavigator>(Lifetime.Scoped);
        }

        /// <inheritdoc/>
        protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.InitializeRoutine(handle, scope);

            DebugLog.Info("Enter GameSession");
        }

        /// <inheritdoc/>
        protected override void Terminate(TransitionHandle<INavNode> handle) {
            DebugLog.Info("Exit GameSession");
            
            base.Terminate(handle);
        }
    }
}