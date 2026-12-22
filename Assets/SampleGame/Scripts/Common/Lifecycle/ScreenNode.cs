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
        private UIScreenManager _screens;

        /// <inheritdoc/>
        protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
            yield return Wait(_screens.LoadAsync<TScreen, TPresenter>(CreatePresenter, scope.Token));
        }

        /// <inheritdoc/>
        protected override IEnumerator OpenRoutine(TransitionHandle<INavNode> handle, IScope scope, bool immediate) {
            yield return Wait(_screens.ShowAsync<TPresenter>(immediate, scope.Token, handle.Direction));
        }

        /// <inheritdoc/>
        protected override IEnumerator CloseRoutine(TransitionHandle<INavNode> handle, IScope scope, bool immediate) {
            yield return Wait(_screens.HideAsync<TPresenter>(immediate, scope.Token, handle.Direction));
        }

        /// <inheritdoc/>
        protected override void Unload(TransitionHandle<INavNode> handle) => _screens.UnloadAsync<TPresenter>().Forget();

        /// <summary>
        /// 画面の Presenter を生成し、ノードの Resolver から依存を注入する
        /// </summary>
        private TPresenter CreatePresenter() {
            var presenter = new TPresenter();
            Resolver.Inject(presenter);
            return presenter;
        }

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