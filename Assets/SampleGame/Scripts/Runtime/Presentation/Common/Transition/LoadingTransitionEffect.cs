using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using GameFramework;

namespace SampleGame.Presentation {
    /// <summary>
    /// 遷移中に背面の UI を覆うローディング画面を制御する
    /// </summary>
    public class LoadingTransitionEffect : ITransitionEffect {
        private readonly Func<UniTask> _show;
        private readonly Func<bool, UniTask> _hide;
        private bool _needsHide;

        /// <summary>
        /// ローディング画面の表示と非表示を行う処理を受け取る
        /// </summary>
        /// <param name="show">ローディング画面を表示する処理</param>
        /// <param name="hide">即時指定を受け取り、ローディング画面を閉じる処理</param>
        public LoadingTransitionEffect(Func<UniTask> show, Func<bool, UniTask> hide) {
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
            yield return _hide(false).ToCoroutine(exceptionHandler: exception => throw exception);
            _needsHide = false;
        }

        /// <summary>
        /// 遷移終了
        /// </summary>
        void ITransitionEffect.EndTransition() {
            if (_needsHide) {
                _needsHide = false;
                _hide(true).Forget();
            }
        }
    }
}