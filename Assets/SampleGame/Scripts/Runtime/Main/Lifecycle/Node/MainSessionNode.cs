using System.Collections;
using System;
using Cysharp.Threading.Tasks;
using GameFramework.NavigationSystem;
using GameFramework.UISystem;
using GameFramework;
using SampleGame.Application;
using SampleGame.Infrastructure;
using SampleGame.Lifecycle;
using SampleGame.Main.Presentation;
using SampleGame.Presentation;
using SampleGame.View;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using VContainer;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// アプリの最上位 Session と常駐 UI の生存期間を管理する
    /// </summary>
    public sealed class MainSessionNode : SessionNode {
        private const string ScreenRootAddress = "Assets/SampleGame/Gameplay/Installer/Main/pfb_main_installer.prefab";

        [Inject]
        private UIScreenManager _screenManager;
        [Inject]
        private UIDialogManager _dialogManager;

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) {
            base.Configure(builder);
            builder.Register<IAudioAssetRepository, AudioAssetRepository>(Lifetime.Singleton);
            builder.Register<AudioManager>(Lifetime.Singleton).AsSelf().As<ICueSheetRegistry>();
            builder.Register<IDefenseRecordRepository, DefenseRecordRepository>(Lifetime.Singleton);
            builder.Register<UIScreenFocus>(Lifetime.Singleton);
            builder.Register<UIScreenManager>(Lifetime.Singleton);
            builder.Register<UIDialogManager>(Lifetime.Singleton);
            builder.Register<IBackdropService, BackdropService>(Lifetime.Singleton);
            builder.Register<ILoadingScreenService, LoadingScreenService>(Lifetime.Singleton);
            builder.Register<IDialogNavigator, DialogNavigator>(Lifetime.Singleton);
        }

        /// <inheritdoc/>
        protected override IEnumerator RegisterInstallerPrefabsRoutine(InstallerPrefabBuilder builder, IScope scope) {
            var handle = Addressables.LoadAssetAsync<GameObject>(ScreenRootAddress);
            scope.ExpiredEvent += () => Addressables.Release(handle);
            yield return handle;

            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null) {
                throw new InvalidOperationException($"UI installer prefab '{ScreenRootAddress}' could not be loaded.", handle.OperationException);
            }

            builder.AddPrefab(handle.Result);
        }

        /// <inheritdoc/>
        protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.LoadRoutine(handle, scope);

            var audioManager = Resolver.Resolve<AudioManager>();
            yield return audioManager.InitializeAsync(scope.Token).ToCoroutine(exceptionHandler: exception => throw exception);
            Sound.Bind(audioManager, scope);
            var scheduler = Resolver.Resolve<UpdateScheduler>();
            scheduler.RegisterUpdate(UpdateOrder.UI, _screenManager.Tick).RegisterTo(scope);
            scheduler.RegisterLateUpdate(LateUpdateOrder.UI, _screenManager.LateTick).RegisterTo(scope);
            scheduler.RegisterUpdate(UpdateOrder.UI, _dialogManager.Tick).RegisterTo(scope);
            scheduler.RegisterLateUpdate(LateUpdateOrder.UI, _dialogManager.LateTick).RegisterTo(scope);

            yield return UniTask.WhenAll(
                LoadScreenAsync<BackdropUIScreen, BackdropScreenPresenter>(scope),
                LoadScreenAsync<UIScreen, LoadingScreenPresenter>(scope),
                LoadScreenAsync<FaderUIScreen, FaderScreenPresenter>(scope),
                LoadScreenAsync<NotificationUIScreen, NotificationScreenPresenter>(scope),
                LoadDialogAsync<MessageUIScreen, MessageDialogPresenter>(scope),
                LoadDialogAsync<SelectionUIScreen, SelectionDialogPresenter>(scope)
            ).ToCoroutine(exceptionHandler: exception => throw exception);

            yield return _screenManager.ShowAsync<BackdropScreenPresenter>(immediate: true, cancellationToken: scope.Token)
                .ToCoroutine(exceptionHandler: exception => throw exception);
            yield return _screenManager.ShowAsync<FaderScreenPresenter>(immediate: true, cancellationToken: scope.Token)
                .ToCoroutine(exceptionHandler: exception => throw exception);
        }

        /// <inheritdoc/>
        protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.InitializeRoutine(handle, scope);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            UnityEngine.Application.targetFrameRate = 60;
        }

        /// <summary>
        /// Screen をロードし、Main Session のロードスコープの終了時に解放する
        /// </summary>
        /// <typeparam name="TScreen">ロードする Screen の型</typeparam>
        /// <typeparam name="TPresenter">ロードする Screen の Presenter 型</typeparam>
        /// <param name="scope">ロードを中止するトークンを持つスコープ</param>
        private UniTask LoadScreenAsync<TScreen, TPresenter>(IScope scope)
            where TScreen : UIScreen
            where TPresenter : UIScreenPresenter<TScreen>, new() {
            scope.ExpiredEvent += _screenManager.Unload<TPresenter>;
            return _screenManager.LoadAsync<TScreen, TPresenter>(Resolver, scope.Token);
        }

        /// <summary>
        /// Dialog をロードし、Main Session のロードスコープの終了時に登録を解除する
        /// </summary>
        /// <typeparam name="TScreen">ロードする Dialog の View 型</typeparam>
        /// <typeparam name="TPresenter">ロードする Dialog の Presenter 型</typeparam>
        /// <param name="scope">ロードを中止するトークンを持つスコープ</param>
        private UniTask LoadDialogAsync<TScreen, TPresenter>(IScope scope)
            where TScreen : UIScreen
            where TPresenter : UIScreenPresenter<TScreen>, new() {
            scope.ExpiredEvent += _dialogManager.Unload<TPresenter>;
            return _dialogManager.LoadAsync<TScreen, TPresenter>(Resolver, scope.Token);
        }
    }
}
