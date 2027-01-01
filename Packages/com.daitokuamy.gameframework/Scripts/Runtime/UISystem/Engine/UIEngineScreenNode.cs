using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework.NavigationSystem;

namespace GameFramework.UISystem {
    /// <summary>
    /// ロード済み Screen の表示を Navigation の開閉ライフサイクルに接続する基底クラス
    /// </summary>
    public abstract class UIEngineScreenNode<TPresenter> : ScreenNode where TPresenter : UIScreenPresenter {
        /// <summary>所属 Session から解決する UI Engine</summary>
        protected virtual UIScreenEngine ScreenEngine => Resolve<UIScreenEngine>();

        /// <inheritdoc/>
        protected override IEnumerator OpenRoutine(TransitionHandle<INavNode> handle, IScope cancelScope, bool immediate) {
            var operation = ScreenEngine.ShowAsync<TPresenter>(immediate, cancelScope.Token, handle.Direction);
            while (operation.Status == UniTaskStatus.Pending) {
                yield return null;
            }

            operation.GetAwaiter().GetResult();
        }

        /// <inheritdoc/>
        protected override IEnumerator CloseRoutine(TransitionHandle<INavNode> handle, IScope cancelScope, bool immediate) {
            var operation = ScreenEngine.HideAsync<TPresenter>(immediate, cancelScope.Token, handle.Direction);
            while (operation.Status == UniTaskStatus.Pending) {
                yield return null;
            }

            operation.GetAwaiter().GetResult();
        }
    }
}