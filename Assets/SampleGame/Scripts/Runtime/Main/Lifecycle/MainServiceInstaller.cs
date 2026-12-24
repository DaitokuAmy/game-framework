using GameFramework.NavigationSystem;
using SampleGame.Lifecycle;
using UnityEngine;
using VContainer;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// Main セッションで共有する UI のルートを登録
    /// </summary>
    public sealed class MainServiceInstaller : ServiceInstaller {
        [SerializeField]
        private UIScreenRoot _screenRoot;

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) => builder.RegisterInstance(_screenRoot);
    }
}
