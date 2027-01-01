using GameFramework.BootSystem;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// シーンの直接再生時に開始ノードを指定する
    /// </summary>
    public sealed class IntroductionBootstrapStarter : BootstrapStarter {
        /// <inheritdoc/>
        protected override int NodeId => AppNavigator.Id.TitleTop;
    }
}