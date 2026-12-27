using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.NavigationSystem;
using SampleGame.Battle.Application;
using SampleGame.Battle.DomainService;
using SampleGame.Battle.Infrastructure;
using VContainer;

namespace SampleGame.Battle.Lifecycle {
    /// <summary>
    /// バトル中の機能の生存期間を管理するセッション
    /// </summary>
    public sealed class BattleSessionNode : AdditiveSceneSessionNode {
        [Inject]
        private SessionUseCase _sessionUseCase;

        private string _missionId;

        /// <inheritdoc/>
        protected override string ScenePath => "Assets/SampleGame/Scenes/battle.unity";

        /// <summary>
        /// 出撃先として確定したミッションを指定する
        /// </summary>
        /// <param name="missionId">確定したミッションの ID</param>
        public void SetMissionId(string missionId) {
            if (string.IsNullOrWhiteSpace(missionId)) {
                throw new ArgumentException("A mission ID is required.", nameof(missionId));
            }

            _missionId = missionId;
        }

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) {
            base.Configure(builder);
            builder.Register<IMasterRepository, MasterRepository>(Lifetime.Scoped);
            builder.Register<IActorAssetRepository, ActorAssetRepository>(Lifetime.Scoped);
            builder.Register<IStageActorCoordinator, StageActorCoordinator>(Lifetime.Scoped);
            builder.Register<IPlayerActorCoordinator, PlayerActorCoordinator>(Lifetime.Scoped).WithParameter(LoadedScene);
            builder.Register<ICameraActorCoordinator, CameraActorCoordinator>(Lifetime.Scoped).WithParameter(LoadedScene);
            builder.Register<ModelStore>(Lifetime.Scoped);
            builder.Register<BattleDomainService>(Lifetime.Scoped);
            builder.Register<SessionUseCase>(Lifetime.Scoped);
            builder.Register<PlayerUseCase>(Lifetime.Scoped);
            builder.Register<CameraUseCase>(Lifetime.Scoped);
            builder.Register<IPlayerContactSensorGateway, PlayerContactSensorGateway>(Lifetime.Scoped);
            builder.Register<IUserInputGateway>(resolver => new UserInputGateway(resolver.Resolve<UnityUserInputSource>()), Lifetime.Scoped);
            builder.RegisterBuildCallback(resolver => resolver.Inject(resolver.Resolve<IUserInputGateway>()));
        }

        /// <inheritdoc/>
        protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.LoadRoutine(handle, scope);

            yield return _sessionUseCase.LoadAsync(_missionId, scope.Token).ToCoroutine();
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
        protected override void Unload(TransitionHandle<INavNode> handle) {
            _sessionUseCase.Unload();
            base.Unload(handle);
        }

        /// <inheritdoc/>
        protected override void Release() {
            _sessionUseCase = null;
            base.Release();
        }
    }
}
