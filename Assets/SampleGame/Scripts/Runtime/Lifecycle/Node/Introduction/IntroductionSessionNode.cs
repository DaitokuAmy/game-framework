using GameFramework.NavigationSystem;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// Introduction用のSessionNode
    /// </summary>
    public class IntroductionSessionNode : SceneSessionNode {
        /// <inheritdoc/>
        protected override string ScenePath => "Assets/SampleGame/Scenes/introduction.unity";
    }
}