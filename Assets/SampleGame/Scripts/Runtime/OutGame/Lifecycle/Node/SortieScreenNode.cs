using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using GameFramework;
using GameFramework.NavigationSystem;
using SampleGame.Lifecycle;
using SampleGame.OutGame.Application;
using VContainer;
using SampleGame.OutGame.Presentation;
using SampleGame.OutGame.View;


namespace SampleGame.OutGame.Lifecycle {
    /// <summary>
    /// 出撃画面用の基礎ScreenNode
    /// </summary>
    public class SortieScreenNode : SampleGame.Lifecycle.ScreenNode<SortieBaseUIScreen, SortieBaseScreenPresenter> {
        [Inject]
        private ISortiePreviewCoordinator _preview;

        /// <inheritdoc/>
        protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return base.LoadRoutine(handle, scope);
            yield return ScreenManager.LoadAsync<UIScreen, SortieBackgroundScreenPresenter>(Resolver, scope.Token, background: true)
                .ToCoroutine(exceptionHandler: exception => throw exception);
        }

        /// <inheritdoc/>
        protected override IEnumerator OpenRoutine(TransitionHandle<INavNode> handle, IScope scope, bool immediate) {
            yield return ScreenManager.ShowAsync<SortieBackgroundScreenPresenter>(true, scope.Token)
                .ToCoroutine(exceptionHandler: exception => throw exception);
            yield return base.OpenRoutine(handle, scope, immediate);
        }

        /// <inheritdoc/>
        protected override IEnumerator CloseRoutine(TransitionHandle<INavNode> handle, IScope scope, bool immediate) {
            yield return base.CloseRoutine(handle, scope, immediate);
            yield return ScreenManager.HideAsync<SortieBackgroundScreenPresenter>(true, scope.Token)
                .ToCoroutine(exceptionHandler: exception => throw exception);
        }

        /// <inheritdoc/>
        protected override void Unload(TransitionHandle<INavNode> handle) {
            ScreenManager.UnloadAsync<SortieBackgroundScreenPresenter>().Forget();
            _preview.Release();
            base.Unload(handle);
        }
    }
}
