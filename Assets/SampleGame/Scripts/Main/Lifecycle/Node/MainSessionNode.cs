using System.Collections;
using System.Threading;
using System;
using Cysharp.Threading.Tasks;
using GameFramework.NavigationSystem;
using GameFramework.UISystem;
using GameFramework;
using SampleGame.Application;
using SampleGame.Lifecycle;
using SampleGame.Main.Presentation;
using SampleGame.Presentation;
using SampleGame.View;
using SampleGameEngine;
using UnityEngine;
using VContainer;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// アプリの最上位 Session と常駐 UI の生存期間を管理する
    /// </summary>
    public sealed class MainSessionNode : SessionNode {
        [Inject]
        private UIScreenManager _screens;

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) {
            base.Configure(builder);
            builder.Register<IDialogNavigator, DialogNavigator>(Lifetime.Scoped);
        }

        /// <inheritdoc/>
        protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.LoadRoutine(handle, scope);
            var dialogPrefabs = new UIPrefabLoader().RegisterTo(scope);
            yield return UniTask.WhenAll(
                LoadScreenAsync<BackdropUIScreen>("pfb_ui_resident_backdrop_screen", scope),
                LoadScreenAsync<UIScreen>("pfb_ui_resident_loading_screen", scope),
                LoadScreenAsync<FaderUIScreen>("pfb_ui_resident_fader_screen", scope),
                LoadScreenAsync<NotificationUIScreen>("pfb_ui_resident_notification_screen", scope),
                PreloadDialogAsync(dialogPrefabs, MessagePresenter.AssetId, scope.Token),
                PreloadDialogAsync(dialogPrefabs, SelectionPresenter.AssetId, scope.Token)
            ).ToCoroutine(exceptionHandler: exception => throw exception);

            yield return _screens.ShowAsync<ResidentPresenter<BackdropUIScreen>>(immediate: true, cancellationToken: scope.Token)
                .ToCoroutine(exceptionHandler: exception => throw exception);
            yield return _screens.ShowAsync<ResidentPresenter<FaderUIScreen>>(immediate: true, cancellationToken: scope.Token)
                .ToCoroutine(exceptionHandler: exception => throw exception);
        }

        /// <inheritdoc/>
        protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.InitializeRoutine(handle, scope);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            UnityEngine.Application.targetFrameRate = 60;
        }

        /// <summary>
        /// Screen をロードし、Session の終了時に解放する
        /// </summary>
        private UniTask LoadScreenAsync<TScreen>(string prefabName, IScope scope) where TScreen : UIScreen {
            scope.ExpiredEvent += () => _screens.UnloadAsync<ResidentPresenter<TScreen>>().Forget();
            return _screens.LoadAsync<TScreen, ResidentPresenter<TScreen>>(() => new ResidentPresenter<TScreen>(prefabName), scope.Token);
        }

        /// <summary>
        /// Presenter を生成せずに共有 Dialog の Prefab を常駐ロードする
        /// </summary>
        private async UniTask PreloadDialogAsync(UIPrefabLoader loader, string assetId, CancellationToken cancellationToken) {
            var prefab = await loader.LoadAsync(assetId, cancellationToken);
            if (prefab == null) {
                throw new InvalidOperationException($"UI prefab '{assetId}' was not found.");
            }
        }
    }
}
