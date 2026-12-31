using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.NavigationSystem;
using GameFramework.VfxSystem;
using SampleGame.Application;
using SampleGame.Infrastructure;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.DomainService;
using SampleGame.OutGame.Infrastructure;
using SampleGame.OutGame.Presentation;
using SampleGame.OutGame.View;
using VContainer;
using SampleGame.Lifecycle;
using SceneSessionNode = SampleGame.Lifecycle.SceneSessionNode;

namespace SampleGame.OutGame.Lifecycle {
    /// <summary>
    /// OutGame用のSessionNode
    /// </summary>
    public class OutGameSessionNode : SceneSessionNode {
        [Inject]
        private SessionUseCase _sessionUseCase;

        /// <inheritdoc/>
        protected override string ScenePath => "Assets/SampleGame/Scenes/out_game.unity";

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) {
            base.Configure(builder);
            builder.Register<IMasterRepository, MasterRepository>(Lifetime.Singleton);
            builder.Register<IUIAssetRepository, UIAssetRepository>(Lifetime.Singleton);
            builder.Register<ISortiePreviewCoordinator, SortiePreviewCoordinator>(Lifetime.Scoped).WithParameter(LoadedScene);

            builder.Register<ModelStore>(Lifetime.Singleton);
            builder.Register<SortieDomainService>(Lifetime.Singleton);
            builder.Register<LoadoutDomainService>(Lifetime.Singleton);

            builder.Register<SessionUseCase>(Lifetime.Singleton);
            builder.Register<IUserInputGateway>(resolver => new UserInputGateway(resolver.Resolve<UnityUserInputSource>()), Lifetime.Singleton);
            builder.RegisterBuildCallback(resolver => resolver.Inject(resolver.Resolve<IUserInputGateway>()));
            builder.Register<SortieUseCase>(Lifetime.Singleton);

            builder.Register<SortieViewModel>(Lifetime.Singleton)
                .AsSelf()
                .As<ISortieViewModelPort>()
                .As<ISortieMissionSelectViewModel>();
        }

        /// <inheritdoc/>
        protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.LoadRoutine(handle, scope);
            yield return _sessionUseCase.LoadAsync(scope.Token).ToCoroutine(exceptionHandler: exception => throw exception);
        }

        /// <inheritdoc/>
        protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.InitializeRoutine(handle, scope);
            _sessionUseCase.Initialize();
        }

        /// <inheritdoc/>
        protected override void Activate(TransitionHandle<INavNode> handle, IScope scope) {
            base.Activate(handle, scope);
            _sessionUseCase.Activate();
        }

        /// <inheritdoc/>
        protected override void Deactivate(TransitionHandle<INavNode> handle) {
            _sessionUseCase.Deactivate();
            base.Deactivate(handle);
        }

        /// <inheritdoc/>
        protected override void Release() {
            base.Release();
            ParticleSystemPlayback.ClearAllCaches();
        }
    }
}
