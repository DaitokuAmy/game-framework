using Cysharp.Threading.Tasks;
using SampleGame.Application;
using VContainer;

namespace SampleGame.Introduction.Application {
    /// <summary>
    /// タイトル画面からの操作を進める
    /// </summary>
    public sealed class TitleUseCase {
        [Inject]
        private IAppNavigator _appNavigator;

        /// <summary>
        /// ゲームを開始し、出撃画面を開く
        /// </summary>
        public UniTask StartGameAsync() => _appNavigator.TransitionToSortieTopAsync();

        /// <summary>
        /// タイトルのオプションを開く
        /// </summary>
        public UniTask OpenOptionsAsync() => _appNavigator.TransitionToTitleOptionAsync();

        /// <summary>
        /// 一つ前の画面に戻る
        /// </summary>
        public void Back() => _appNavigator.Back();
    }
}
