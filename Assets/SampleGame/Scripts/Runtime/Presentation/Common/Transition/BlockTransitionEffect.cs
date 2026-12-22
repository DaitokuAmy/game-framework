using System.Collections;
using GameFramework;
using SampleGameEngine;

namespace SampleGame.Presentation {
    /// <summary>
    /// GraphicsRaycastをブロックするTransitionEffect
    /// </summary>
    public class BlockTransitionEffect : ITransitionInputBlocker {
        private readonly BlockUIScreen _screen;
        private BlockUIScreen.Handle _handle;

        /// <summary>
        /// 入力を遮断する常駐 Screen を受け取る
        /// </summary>
        public BlockTransitionEffect(BlockUIScreen screen) {
            _screen = screen;
        }

        /// <summary>
        /// 遷移開始
        /// </summary>
        void ITransitionEffect.BeginTransition() {
            _handle = _screen.StartBlocking(100);
        }

        /// <summary>
        /// 開始ルーチン
        /// </summary>
        IEnumerator ITransitionEffect.EnterEffectRoutine() {
            yield break;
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
            yield break;
        }

        /// <summary>
        /// 遷移終了
        /// </summary>
        void ITransitionEffect.EndTransition() {
            _handle.Dispose();
        }
    }
}