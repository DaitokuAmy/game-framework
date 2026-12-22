using System;
using GameFramework;
using SampleGame.Lifecycle;
using SampleGame.Main.Presentation;
using SampleGame.Presentation;
using SampleGameEngine;
using VContainer;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// 常駐 Backdrop に暗幕の表示要求を渡す
    /// </summary>
    internal sealed class BackdropService : IBackdropService {
        [Inject]
        private UIScreenManager _screenManager;

        /// <inheritdoc/>
        public IDisposable ShowBehind(int sortingOrder) {
            return _screenManager.TryGetPresenter<ResidentPresenter<BackdropUIScreen>>(out var presenter)
                ? presenter.ScreenView.Show(sortingOrder - 1)
                : DisposableHandle.Empty;
        }
    }
}
