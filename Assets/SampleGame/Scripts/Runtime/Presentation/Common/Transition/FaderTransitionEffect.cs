using System.Collections;
using GameFramework;
using GameFramework.UISystem;
using UnityEngine;

namespace SampleGame.Presentation {
    /// <summary>
    /// Faderを使ったTransitionEffect
    /// </summary>
    public class FaderTransitionEffect : ITransitionEffect {
        private readonly FaderUIScreen _screen;
        private readonly Color _color;
        private readonly float _fadeInDuration;
        private readonly float _fadeOutDuration;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FaderTransitionEffect(FaderUIScreen screen, Color color, float fadeOutDuration = 0.2f, float fadeInDuration = 0.2f) {
            _screen = screen;
            _color = color;
            _fadeOutDuration = fadeOutDuration;
            _fadeInDuration = fadeInDuration;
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
            yield return _screen.FadeOutAsync("Color", _color, _fadeOutDuration);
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
            yield return _screen.FadeInAsync("Color", _fadeInDuration);
        }

        /// <summary>
        /// 遷移終了
        /// </summary>
        void ITransitionEffect.EndTransition() {
        }
    }
}