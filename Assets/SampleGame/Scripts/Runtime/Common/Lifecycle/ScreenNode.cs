using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework.NavigationSystem;
using GameFramework.UISystem;
using GameFramework;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// Navigation のロード、開閉、解放を画面管理に接続する
    /// </summary>
    /// <typeparam name="TScreen">対応する View 型</typeparam>
    /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
    public abstract class ScreenNode<TScreen, TPresenter> : GameFramework.NavigationSystem.ScreenNode
        where TScreen : UIScreen where TPresenter : UIScreenPresenter<TScreen>, new() {
        [Inject]
        private UIScreenManager _screenManager;

        /// <summary>画面の生成と表示を管理する共有インスタンス</summary>
        protected UIScreenManager ScreenManager => _screenManager;

        /// <inheritdoc/>
        protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return Wait(_screenManager.LoadAsync<TScreen, TPresenter>(Resolver, scope.Token));
        }

        /// <inheritdoc/>
        protected override IEnumerator OpenRoutine(TransitionHandle<INavNode> handle, IScope scope, bool immediate) {
            yield return Wait(_screenManager.ShowAsync<TPresenter>(immediate, scope.Token, handle.Direction));
        }

        /// <inheritdoc/>
        protected override IEnumerator CloseRoutine(TransitionHandle<INavNode> handle, IScope scope, bool immediate) {
            yield return Wait(_screenManager.HideAsync<TPresenter>(immediate, scope.Token, handle.Direction));
        }

        /// <inheritdoc/>
        protected override void Unload(TransitionHandle<INavNode> handle) => _screenManager.UnloadAsync<TPresenter>().Forget();

        /// <summary>
        /// Navigation の更新で画面操作の完了を待つ
        /// </summary>
        /// <param name="operation">完了を待つ画面操作</param>
        private static IEnumerator Wait(UniTask operation) {
            while (operation.Status == UniTaskStatus.Pending) {
                yield return null;
            }

            operation.GetAwaiter().GetResult();
        }
    }
}
