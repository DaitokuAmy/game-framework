using System.Collections;
using GameFramework;
using SampleGameEngine;

namespace SampleGame.Presentation {
    /// <summary>
    /// GraphicsRaycastをブロックするTransitionEffect
    /// </summary>
    public class BlockTransitionEffect : ITransitionInputBlocker {
        private BlockUIScreen.Handle _handle;
        
        /// <summary>
        /// 遷移開始
        /// </summary>
        void ITransitionEffect.BeginTransition(){
            _handle = ResidentUIUtility.StartBlocking();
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
        void ITransitionEffect.EndTransition(){
            _handle.Dispose();
        }
    }
}