using System;
using GameFramework;
using SampleGame.Presentation;
using SampleGameEngine;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// 常駐 Backdrop に暗幕の表示要求を渡す
    /// </summary>
    internal sealed class BackdropService : IBackdropService {
        private readonly UIScreenManager _screens;

        /// <summary>
        /// ロード済みの Backdrop を取得する Screen Manager を設定する
        /// </summary>
        /// <param name="screens">常駐 Screen を管理する Manager</param>
        internal BackdropService(UIScreenManager screens) {
            _screens = screens;
        }

        /// <inheritdoc/>
        public IDisposable ShowBehind(int sortingOrder) {
            return _screens.TryGetPresenter<MainSessionNode.ResidentPresenter<BackdropUIScreen>>(out var presenter)
                ? presenter.ScreenView.Show(sortingOrder - 1)
                : DisposableHandle.Empty;
        }
    }
}
