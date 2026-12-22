using System;
using System.Collections;
using GameFramework;
using GameFramework.BootSystem;
using GameFramework.NavigationSystem;
using SampleGame.Application;
using SampleGame.Presentation;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.AddressableAssets;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// アプリケーションのメインシステム
    /// </summary>
    [DefaultExecutionOrder(-1)]
    public partial class MainSystem : MainSystemBase {
        /// <summary>
        /// スタート時の引数
        /// </summary>
        public struct StartArgs {
            public int NodeId;
            public Action<ScreenNode> SetupAction;
        }

        /// <summary>
        /// リブート時の引数
        /// </summary>
        public struct RebootArgs {
            public int NodeId;
            public Action<ScreenNode> SetupAction;
        }

        [SerializeField]
        private UIScreenRoot _screenRoot;

        private DisposableScope _globalScope;
        private IObjectResolver _globalResolver;
        private UpdateScheduler _updateScheduler;

        /// <inheritdoc/>
        protected override void PreStartInternal(object[] args) {
            _globalScope = new DisposableScope();

            var builder = new ContainerBuilder();

            _updateScheduler = new UpdateScheduler().RegisterTo(_globalScope);
            builder.RegisterInstance(_updateScheduler);

            var screens = new UIScreenManager(_screenRoot.Canvas).RegisterTo(_globalScope);
            builder.RegisterInstance(screens);
            _updateScheduler.RegisterUpdate(UpdateOrder.UI, screens.Tick).RegisterTo(_globalScope);
            _updateScheduler.RegisterLateUpdate(LateUpdateOrder.UI, screens.LateTick).RegisterTo(_globalScope);

            var backdrop = new BackdropService(screens);
            builder.RegisterInstance<IBackdropService>(backdrop);

            var dialogs = new UIDialogManager(_screenRoot.Canvas).RegisterTo(_globalScope);
            builder.RegisterInstance(dialogs);
            builder.Register<IDialogNavigator, DialogNavigator>(Lifetime.Singleton);
            _updateScheduler.RegisterUpdate(UpdateOrder.UI, dialogs.Tick).RegisterTo(_globalScope);
            _updateScheduler.RegisterLateUpdate(LateUpdateOrder.UI, dialogs.LateTick).RegisterTo(_globalScope);

            var appNavigator = new AppNavigator(screens);
            builder.RegisterInstance<IAppNavigator>(appNavigator);
            appNavigator.RegisterUpdate(_updateScheduler, (int)UpdateOrder.Controller);

            _globalResolver = builder.Build().RegisterTo(_globalScope);

            // AppNavigator初期化
            appNavigator.RegisterTo(_globalScope);
            appNavigator.Initialize(_globalResolver);

            // DeltaTimeProvider初期化
            LayeredTime.DefaultProvider = new UnityDeltaTimeProvider();
        }

        /// <inheritdoc/>
        protected override IEnumerator StartRoutineInternal(object[] args) {
            var startArgs = ParseStartArgs(args);

            // Addressables初期化
            yield return Addressables.InitializeAsync();

            // Debug初期化
            SetupDebug();

            // 開始Nodeへの遷移
            _globalResolver.Resolve<IAppNavigator>().TransitionTo(startArgs.NodeId, false, startArgs.SetupAction);
        }

        /// <inheritdoc/>
        protected override IEnumerator RebootRoutineInternal(object[] args) {
            var rebootArgs = ParseRebootArgs(args);

            // 開始Nodeにリセット遷移
            _globalResolver.Resolve<IAppNavigator>().TransitionTo(rebootArgs.NodeId, true, rebootArgs.SetupAction);

            yield break;
        }

        /// <summary>
        /// Start時引数の解析
        /// </summary>
        private StartArgs ParseStartArgs(object[] args) {
            var startArgs = new StartArgs();
            if (args.Length > 0) {
                startArgs = (StartArgs)args[0];
            }
            else {
                startArgs.NodeId = AppNavigator.Id.TitleTop;
                startArgs.SetupAction = null;
            }

            return startArgs;
        }

        /// <summary>
        /// Reboot時引数の解析
        /// </summary>
        private RebootArgs ParseRebootArgs(object[] args) {
            var rebootArgs = new RebootArgs();
            if (args.Length > 0) {
                rebootArgs = (RebootArgs)args[0];
            }
            else {
                rebootArgs.NodeId = AppNavigator.Id.TitleTop;
                rebootArgs.SetupAction = null;
            }

            return rebootArgs;
        }

        /// <summary>
        /// Update処理
        /// </summary>
        private void Update() {
            _updateScheduler.Update();
        }

        /// <summary>
        /// LateUpdate処理
        /// </summary>
        private void LateUpdate() {
            _updateScheduler.LateUpdate();
        }

        /// <summary>
        /// FixedUpdate処理
        /// </summary>
        private void FixedUpdate() {
            _updateScheduler.FixedUpdate();
        }

        /// <summary>
        /// 破棄処理
        /// </summary>
        private void OnDestroy() {
            OnApplicationQuit();
        }

        /// <summary>
        /// 破棄処理
        /// </summary>
        private void OnApplicationQuit() {
            CleanupDebug();
            _globalScope.Dispose();
        }
    }
}
