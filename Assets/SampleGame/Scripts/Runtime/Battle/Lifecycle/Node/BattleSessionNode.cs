using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.NavigationSystem;
using SampleGame.Battle.Application;
using SampleGame.Battle.DomainService;
using SampleGame.Battle.Infrastructure;
using SampleGame.Battle.Presentation;
using SampleGame.Battle.View;
using SampleGame.Core;
using SampleGame.Lifecycle;
using SampleGameEngine;
using UnityEngine;
using VContainer;

namespace SampleGame.Battle.Lifecycle {
    /// <summary>
    /// バトル中の機能の生存期間を管理するセッション
    /// </summary>
    public sealed class BattleSessionNode : AdditiveSceneSessionNode {
        [Inject]
        private SessionUseCase _sessionUseCase;
        [Inject]
        private DefenseUseCase _defenseUseCase;
        [Inject]
        private UIScreenManager _screenManager;

        private SortiePlan _plan;

        /// <inheritdoc/>
        protected override string ScenePath => "Assets/SampleGame/Scenes/battle.unity";

        /// <summary>
        /// 出撃先として確定したミッションを指定する
        /// </summary>
        /// <param name="plan">確定した出撃条件</param>
        public void SetPlan(SortiePlan plan) {
            if (string.IsNullOrWhiteSpace(plan.MissionId)) {
                throw new ArgumentException("A mission ID is required.", nameof(plan));
            }

            _plan = plan;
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
            builder.Register<DefenseDomainService>(Lifetime.Scoped);
            builder.Register<DefensePresenter>(Lifetime.Scoped).AsSelf().As<IDefenseViewPort>();
            builder.Register<IWeaponSensorGateway, WeaponSensorGateway>(Lifetime.Scoped);
            builder.Register<DefenseUseCase>(Lifetime.Scoped);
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

            scope.ExpiredEvent += _screenManager.Unload<DefenseHudScreenPresenter>;
            yield return _sessionUseCase.LoadAsync(_plan, scope.Token).ToCoroutine(exceptionHandler: error => throw error);
            yield return _screenManager.LoadAsync<DefenseHudUIScreen, DefenseHudScreenPresenter>(Resolver, scope.Token).ToCoroutine(exceptionHandler: error => throw error);
            yield return _screenManager.ShowAsync<DefenseHudScreenPresenter>(true, scope.Token).ToCoroutine(exceptionHandler: error => throw error);
        }

        /// <inheritdoc/>
        protected override void Activate(TransitionHandle<INavNode> handle, IScope scope) {
            base.Activate(handle, scope);

            _sessionUseCase.Activate();
            var scheduler = Resolver.Resolve<UpdateScheduler>();
            scheduler.RegisterUpdate(UpdateOrder.Logic, () => _defenseUseCase.Tick(Time.deltaTime)).RegisterTo(scope);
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
            _screenManager = null;
            _defenseUseCase = null;
            _sessionUseCase = null;
            base.Release();
        }
    }
}
