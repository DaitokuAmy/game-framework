using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.NavigationSystem;
using GameFramework.UISystem;
using SampleGame.Presentation;
using SampleGameEngine;
using UnityEngine;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// アプリの最上位 Session と常駐 UI の生存期間を管理する
    /// </summary>
    public sealed class MainSessionNode : SessionNode {
        /// <summary>常駐 Screen Prefab の格納先</summary>
        private const string ScreenPrefabFolder = "Assets/SampleGame/UI/Resident/Prefabs/Screen";

        /// <summary>
        /// 最上位 Session が保持する Screen を識別する Presenter
        /// </summary>
        internal sealed class ResidentPresenter<TScreen> : UIScreenPresenter<TScreen> where TScreen : UIScreen {
            /// <inheritdoc/>
            public override string ScreenAssetId { get; }
            /// <summary>Presenter に紐づく常駐 View</summary>
            internal TScreen ScreenView => View;

            /// <summary>
            /// 指定された Screen Prefab を参照する
            /// </summary>
            /// <param name="prefabName">常駐 Screen Prefab のファイル名</param>
            internal ResidentPresenter(string prefabName) {
                ScreenAssetId = $"{ScreenPrefabFolder}/{prefabName}.prefab";
            }
        }

        [Inject]
        private UIScreenManager _screens;
        [Inject]
        private UIDialogManager _dialogs;

        /// <inheritdoc/>
        protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.LoadRoutine(handle, scope);
            yield return UniTask.WhenAll(
                LoadScreenAsync<BackdropUIScreen>("pfb_ui_resident_backdrop_screen", scope),
                LoadScreenAsync<BlockUIScreen>("pfb_ui_resident_block_screen", scope),
                LoadScreenAsync<UIScreen>("pfb_ui_resident_loading_screen", scope),
                LoadScreenAsync<FaderUIScreen>("pfb_ui_resident_fader_screen", scope),
                LoadScreenAsync<NotificationUIScreen>("pfb_ui_resident_notification_screen", scope),
                PreloadDialogAsync<MessageUIDialog, UIDialogManager.MessagePresenter>(scope),
                PreloadDialogAsync<SelectionUIDialog, UIDialogManager.SelectionPresenter>(scope)
            ).ToCoroutine(exceptionHandler: exception => throw exception);

            yield return _screens.ShowAsync<ResidentPresenter<BackdropUIScreen>>(immediate: true, cancellationToken: scope.Token)
                .ToCoroutine(exceptionHandler: exception => throw exception);
            yield return _screens.ShowAsync<ResidentPresenter<BlockUIScreen>>(immediate: true, cancellationToken: scope.Token)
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
        /// Dialog を先読みし、Session の終了時に解放する
        /// </summary>
        private UniTask PreloadDialogAsync<TScreen, TPresenter>(IScope scope)
            where TScreen : UIScreen where TPresenter : UIScreenPresenter<TScreen>, new() {
            scope.ExpiredEvent += () => _dialogs.UnloadAsync<TPresenter>().Forget();
            return _dialogs.PreloadAsync<TScreen, TPresenter>(() => new TPresenter(), scope.Token);
        }
    }
}