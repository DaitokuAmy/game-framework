using UnityEngine;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// entry Scene に配置した画面用の Canvas を保持する
    /// </summary>
    public sealed class UIScreenRoot : MonoBehaviour {
        [SerializeField]
        private Canvas _canvas;

        /// <summary>画面の配置先となる Canvas</summary>
        internal Canvas Canvas => _canvas;
    }
}