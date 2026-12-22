using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework;

namespace SampleGame.Presentation {
    /// <summary>
    /// ロード画面を表示するTransitionEffect
    /// </summary>
    public class LoadingTransitionEffect : ITransitionEffect {
        private readonly Func<UniTask> _show;
        private readonly Func<UniTask> _hide;
        private bool _needsHide;

        /// <summary>
        /// ローディング画面の表示と非表示を行う処理を受け取る
        /// </summary>
        public LoadingTransitionEffect(Func<UniTask> show, Func<UniTask> hide) {
            _show = show;
            _hide = hide;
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
            yield return _show().ToCoroutine(exceptionHandler: exception => throw exception);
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
            yield return _hide().ToCoroutine(exceptionHandler: exception => throw exception);
            _needsHide = false;
        }

        /// <summary>
        /// 遷移終了
        /// </summary>
        void ITransitionEffect.EndTransition() {
            if (_needsHide) {
                _needsHide = false;
                _hide().Forget();
            }
        }
    }
}