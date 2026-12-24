using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using SampleGame.Lifecycle;
using SampleGame.Main.Presentation;
using VContainer;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// 常駐ローディング画面を Screen Manager の管理下で開閉する
    /// </summary>
    internal sealed class LoadingScreenService : ILoadingScreenService {
        [Inject]
        private UIScreenManager _screenManager;

        /// <inheritdoc/>
        public bool IsLoaded => _screenManager.TryGetPresenter<ResidentPresenter<UIScreen>>(out _);

        /// <inheritdoc/>
        public UniTask ShowAsync() => _screenManager.ShowAsync<ResidentPresenter<UIScreen>>();

        /// <inheritdoc/>
        public UniTask HideAsync(bool immediate = false) => _screenManager.HideAsync<ResidentPresenter<UIScreen>>(immediate);
    }
}
