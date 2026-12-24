using System;
using GameFramework;
using SampleGame.Lifecycle;
using SampleGame.Main.Presentation;
using SampleGame.Presentation;
using VContainer;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// 常駐 Backdrop に暗幕の表示要求を渡す
    /// </summary>
    internal sealed class BackdropService : IBackdropService {
        [Inject]
        private UIScreenManager _screenManager;

        /// <inheritdoc/>
        public IDisposable ShowBehind(int sortingOrder) => ShowBehind(() => sortingOrder);
        /// <inheritdoc/>
        public IDisposable ShowBehind(Func<int> getSortingOrder) {
            return _screenManager.TryGetPresenter<BackdropScreenPresenter>(out var presenter)
                ? presenter.Show(() => getSortingOrder() - 1)
                : DisposableHandle.Empty;
        }
    }
}
