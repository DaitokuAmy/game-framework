using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework;

namespace SampleGame.Main.Presentation {
    /// <summary>
    /// 遷移中に背面の UI を覆うローディング画面を制御する
    /// </summary>
    public sealed class LoadingTransitionEffect : ITransitionEffect {
        private readonly ILoadingScreenService _loadingScreen;
        private bool _needsHide;

        /// <summary>
        /// ローディング画面の表示と非表示を行う処理を受け取る
        /// </summary>
        /// <param name="loadingScreen">ローディング画面の操作サービス</param>
        public LoadingTransitionEffect(ILoadingScreenService loadingScreen) {
            _loadingScreen = loadingScreen;
        }

        /// <summary>
        /// 遷移開始
        /// </summary>
        void ITransitionEffect.BeginTransition() {
        }

        /// <summary>
        /// 開始ルーチン
        /// </summary>
        IEnumerator ITransitionEffect.EnterEffectRoutine() {
            _needsHide = true;
            yield return _loadingScreen.ShowAsync().ToCoroutine(exceptionHandler: exception => throw exception);
        }

        /// <summary>
        /// 更新処理
        /// </summary>
        void ITransitionEffect.Update() {
        }

        /// <summary>
        /// 終了ルーチン
        /// </summary>
        IEnumerator ITransitionEffect.ExitEffectRoutine() {
            yield return _loadingScreen.HideAsync().ToCoroutine(exceptionHandler: exception => throw exception);
            _needsHide = false;
        }

        /// <summary>
        /// 遷移終了
        /// </summary>
        void ITransitionEffect.EndTransition() {
            if (_needsHide) {
                _needsHide = false;
                _loadingScreen.HideAsync(immediate: true).Forget();
            }
        }
    }
}