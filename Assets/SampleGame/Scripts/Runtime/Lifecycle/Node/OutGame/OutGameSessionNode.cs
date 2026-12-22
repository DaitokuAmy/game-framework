using GameFramework.NavigationSystem;
using SampleGame.Application;
using SampleGame.DomainService;
using SampleGame.Infrastructure;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// OutGame用のSessionNode
    /// </summary>
    public class OutGameSessionNode : SceneSessionNode {
        /// <inheritdoc/>
        protected override string ScenePath => "Assets/SampleGame/Scenes/out_game.unity";

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) {
            base.Configure(builder);
            builder.Register<IDialogNavigator, DialogNavigator>(Lifetime.Scoped);

            SetupInfrastructures(builder);
            SetupManagers(builder);
            SetupDomains(builder);
            SetupApplications(builder);
            SetupFactories(builder);
        }

        /// <summary>
        /// Infrastructure初期化
        /// </summary>
        private void SetupInfrastructures(IContainerBuilder builder) {
            builder.Register<IModelRepository, ModelRepository>(Lifetime.Singleton);
            builder.Register<BodyPrefabRepository>(Lifetime.Singleton);
            builder.Register<EnvironmentSceneRepository>(Lifetime.Singleton);
        }

        /// <summary>
        /// Manager初期化
        /// </summary>
        private void SetupManagers(IContainerBuilder builder) {
            //builder.Register<ActorEntityManager>(Lifetime.Singleton);
            //var cameraManager = ServiceResolver.Resolve<CameraManager>();
            //cameraManager.RegisterTask(TaskOrder.Camera);
        }

        /// <summary>
        /// Domain初期化
        /// </summary>
        private void SetupDomains(IContainerBuilder builder) {
            // builder.Register<OutGameDomainService>(Lifetime.Singleton);
            // builder.Register<CharacterDomainService>(Lifetime.Singleton);
        }

        /// <summary>
        /// Application初期化
        /// </summary>
        private void SetupApplications(IContainerBuilder builder) {
            // builder.Register<OutGameAppService>(Lifetime.Singleton);
        }

        /// <summary>
        /// Factory初期化
        /// </summary>
        private void SetupFactories(IContainerBuilder builder) {
            // builder.Register<ICharacterActorFactory, CharacterActorFactory>(Lifetime.Singleton);
            // builder.Register<IFieldActorFactory, FieldActorFactory>(Lifetime.Singleton);
        }
    }
}