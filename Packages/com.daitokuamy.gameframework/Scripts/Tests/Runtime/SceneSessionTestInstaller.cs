using GameFramework.NavigationSystem;
#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.Tests {
    /// <summary>Session に自分自身を登録し、準備完了の通知を記録するテスト用 Installer</summary>
    internal sealed class SceneSessionTestInstaller : ServiceInstaller, IServiceInjected {
        /// <summary>サービスの準備完了を通知されたか</summary>
        public bool Notified { get; private set; }

        /// <inheritdoc/>
        public void OnServiceInjected() => Notified = true;

#if USE_VCONTAINER
        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) => builder.RegisterInstance(this);
#else
        /// <inheritdoc/>
        protected override void Configure(IServiceRegistry registry) => registry.RegisterInstance(this);
#endif
    }
}
