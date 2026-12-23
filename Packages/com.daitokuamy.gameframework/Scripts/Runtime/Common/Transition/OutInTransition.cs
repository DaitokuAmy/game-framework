using System.Collections;
using UnityEngine;

namespace GameFramework {
    /// <summary>
    /// 閉じてから開く遷移処理
    /// </summary>
    public class OutInTransition : ITransition {
        private readonly bool _closeImmediate;
        private readonly bool _openImmediate;
        private readonly ThreadPriority _backgroundThreadPriority;
        private readonly float _minEffectHoldSeconds;
        
        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="closeImmediate">閉じるアニメーションを即時に行うか</param>
        /// <param name="openImmediate">開くアニメーションを即時に行うか</param>
        /// <param name="backgroundThreadPriority">遷移時のバックグラウンドスレッド優先度</param>
        /// <param name="minEffectHoldSeconds">開始演出の完了から終了演出の開始までの最短秒数</param>
        public OutInTransition(bool closeImmediate = false, bool openImmediate = false,
            ThreadPriority backgroundThreadPriority = ThreadPriority.Normal, float minEffectHoldSeconds = 0.0f) {
            _closeImmediate = closeImmediate;
            _openImmediate = openImmediate;
            _backgroundThreadPriority = backgroundThreadPriority;
            _minEffectHoldSeconds = minEffectHoldSeconds;
        }
        
        /// <inheritdoc/>
        IEnumerator ITransition.TransitionRoutine(ITransitionResolver resolver, bool immediate) {
            var effectHoldUntil = 0.0;
            resolver.Start();

            // 非アクティブ
            resolver.DeactivatePrev();

            // エフェクト開始＆閉じる
            if (_closeImmediate) {
                yield return EnterEffectRoutine();
                yield return resolver.ClosePrevRoutine(true);
            }
            else {
                yield return new MergedCoroutine(EnterEffectRoutine(), resolver.ClosePrevRoutine(immediate));
            }

            // BGスレッド優先度の変更
            var prevThreadPriority = Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = _backgroundThreadPriority;

            // 解放
            resolver.UnloadPrev();

            // 読み込み
            yield return resolver.LoadNextRoutine();
            
            // BGスレッド優先度を戻す
            Application.backgroundLoadingPriority = prevThreadPriority;

            // エフェクト終了＆開く
            if (_openImmediate) {
                yield return resolver.OpenNextRoutine(true);
                yield return ExitEffectRoutine();
            }
            else {
                yield return new MergedCoroutine(ExitEffectRoutine(), resolver.OpenNextRoutine(immediate));
            }

            // アクティブ化
            resolver.ActivateNext();

            resolver.Finish();

            IEnumerator EnterEffectRoutine() {
                yield return resolver.EnterEffectRoutine();
                if (_minEffectHoldSeconds > 0.0f) {
                    effectHoldUntil = Time.realtimeSinceStartupAsDouble + _minEffectHoldSeconds;
                }
            }

            IEnumerator ExitEffectRoutine() {
                while (Time.realtimeSinceStartupAsDouble < effectHoldUntil) {
                    yield return null;
                }

                yield return resolver.ExitEffectRoutine();
            }
        }
    }
}
