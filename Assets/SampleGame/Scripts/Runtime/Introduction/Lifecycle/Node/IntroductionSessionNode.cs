using SampleGame.Lifecycle;
using SampleGame.Introduction.Application;
using VContainer;

namespace SampleGame.Introduction.Lifecycle {
    /// <summary>
    /// Introduction用のSessionNode
    /// </summary>
    public class IntroductionSessionNode : SceneSessionNode {
        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) {
            base.Configure(builder);
            builder.Register<TitleUseCase>(Lifetime.Singleton);
        }

        /// <inheritdoc/>
        protected override string ScenePath => "Assets/SampleGame/Scenes/introduction.unity";
    }
}
