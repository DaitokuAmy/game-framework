using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.NavigationSystem;
using GameFramework.VfxSystem;
using SampleGame.Battle.Application;
using SampleGame.Battle.DomainService;
using SampleGame.Battle.Infrastructure;
using SampleGame.Battle.Presentation;
using SampleGame.Battle.View;
using SampleGame.Core;
using SampleGame.Lifecycle;
using SampleGame.View;
using SampleGameEngine;
using UnityEngine;
using UnityDebugMenu;
using VContainer;

namespace SampleGame.Battle.Lifecycle {
    /// <summary>
    /// バトル中の機能の生存期間を管理するセッション
    /// </summary>
    public sealed class BattleSessionNode : AdditiveSceneSessionNode {
        [Inject]
        private SessionUseCase _sessionUseCase;
        [Inject]
        private BattleFlowUseCase _battleFlowUseCase;
        [Inject]
        private ResultUseCase _resultUseCase;
        [Inject]
        private UIScreenManager _screenManager;
        [Inject]
        private UIDialogManager _dialogManager;
        [Inject]
        private PauseUseCase _pauseUseCase;

        private SortiePlan _plan;
        private BattleDirectPlayDto? _directPlay;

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
            _directPlay = null;
        }

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) {
            base.Configure(builder);
            builder.Register<IMasterRepository, MasterRepository>(Lifetime.Scoped);
            builder.Register<IActorAssetRepository, ActorAssetRepository>(Lifetime.Scoped);
            builder.Register<IStageActorCoordinator, StageActorCoordinator>(Lifetime.Scoped);
            builder.Register<IEnemyActorCoordinator, EnemyActorCoordinator>(Lifetime.Scoped).WithParameter(LoadedScene);
            builder.Register<IPlayerActorCoordinator, PlayerActorCoordinator>(Lifetime.Scoped).WithParameter(LoadedScene);
            builder.Register<IWeaponActorCoordinator, WeaponActorCoordinator>(Lifetime.Scoped).WithParameter(LoadedScene);
            builder.Register<ICameraActorCoordinator, CameraActorCoordinator>(Lifetime.Scoped).WithParameter(LoadedScene);
            builder.Register<ModelStore>(Lifetime.Scoped);
            builder.Register<BattleDomainService>(Lifetime.Scoped);
            builder.Register<BattleProgressDomainService>(Lifetime.Scoped);
            builder.Register<IProjectileViewPort, ProjectilePresenter>(Lifetime.Scoped);
            builder.Register<IRelayActorCoordinator, RelayActorCoordinator>(Lifetime.Scoped).WithParameter(LoadedScene);
            builder.Register<VfxManager>(resolver => {
                var manager = new VfxManager();
                manager.RegisterLateUpdate(resolver.Resolve<UpdateScheduler>(), (int)LateUpdateOrder.Vfx);
                return manager;
            }, Lifetime.Scoped);
            builder.Register<IBattleConfigRepository, BattleConfigRepository>(Lifetime.Scoped);
            builder.Register<IBattleEffectViewPort, BattleEffectPresenter>(Lifetime.Scoped);
            builder.Register<WeaponUseCase>(Lifetime.Scoped);
            builder.Register<HudViewModel>(Lifetime.Scoped).As<IHudViewModelPort>().As<IHudViewModel>();
            builder.Register<IWeaponSensorGateway, WeaponSensorGateway>(Lifetime.Scoped);
            builder.Register<WeaponHitUseCase>(Lifetime.Scoped);
            builder.Register<BattleFlowUseCase>(Lifetime.Scoped);
            builder.Register<ResultUseCase>(Lifetime.Scoped);
            builder.Register<SessionUseCase>(Lifetime.Scoped);
            builder.Register<PauseUseCase>(Lifetime.Scoped);
            builder.Register<IPauseDialogNavigator, PauseDialogNavigator>(Lifetime.Scoped);
            builder.Register<PlayerUseCase>(Lifetime.Scoped);
            builder.Register<CameraUseCase>(Lifetime.Scoped);
            builder.Register<IPlayerContactSensorGateway, PlayerContactSensorGateway>(Lifetime.Scoped);
            builder.Register<IUserInputGateway>(resolver => new UserInputGateway(resolver.Resolve<UnityUserInputSource>()), Lifetime.Scoped);
            builder.RegisterBuildCallback(resolver => resolver.Inject(resolver.Resolve<IUserInputGateway>()));
        }

        /// <inheritdoc/>
        protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.LoadRoutine(handle, scope);

            scope.ExpiredEvent += _screenManager.Unload<HudScreenPresenter>;
            scope.ExpiredEvent += _dialogManager.Unload<PauseDialogPresenter>;
            yield return _sessionUseCase.LoadAsync(_plan, _directPlay, scope.Token).ToCoroutine(exceptionHandler: error => throw error);
            yield return _screenManager.LoadAsync<HudUIScreen, HudScreenPresenter>(Resolver, scope.Token).ToCoroutine(exceptionHandler: error => throw error);
            yield return _dialogManager.LoadAsync<MessageUIScreen, PauseDialogPresenter>(Resolver, scope.Token).ToCoroutine(exceptionHandler: error => throw error);
            yield return _screenManager.ShowAsync<HudScreenPresenter>(true, scope.Token).ToCoroutine(exceptionHandler: error => throw error);
        }

        /// <inheritdoc/>
        protected override void Activate(TransitionHandle<INavNode> handle, IScope scope) {
            base.Activate(handle, scope);

            _sessionUseCase.Activate();
            var inputGateway = Resolver.Resolve<IUserInputGateway>();
            DebugMenu.OnVisibilityChanged += inputGateway.SetDebugMenuVisible;
            scope.ExpiredEvent += () => DebugMenu.OnVisibilityChanged -= inputGateway.SetDebugMenuVisible;
            inputGateway.SetDebugMenuVisible(DebugMenu.IsVisible);
            var scheduler = Resolver.Resolve<UpdateScheduler>();
            scheduler.RegisterUpdate(UpdateOrder.Logic, Tick).RegisterTo(scope);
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
            _pauseUseCase = null;
            _dialogManager = null;
            _screenManager = null;
            _resultUseCase = null;
            _battleFlowUseCase = null;
            _sessionUseCase = null;
            base.Release();
            ParticleSystemPlayback.ClearAllCaches();
        }

        /// <summary>
        /// シーンの直接再生で使う出撃条件を指定する
        /// </summary>
        /// <param name="directPlay">直接再生の設定</param>
        internal void SetDirectPlay(BattleDirectPlayDto directPlay) {
            _directPlay = directPlay;
        }

        /// <summary>
        /// 戦闘の更新と決着後の更新を切り替える
        /// </summary>
        private void Tick() {
            if (_pauseUseCase.IsPaused) {
                return;
            }

            var seconds = Time.deltaTime;
            if (_battleFlowUseCase.Finished) {
                _resultUseCase.Tick(seconds);
                return;
            }

            if (_battleFlowUseCase.Tick(seconds)) {
                _resultUseCase.Start(recordBattle: !_directPlay.HasValue);
            }
        }
    }
}
