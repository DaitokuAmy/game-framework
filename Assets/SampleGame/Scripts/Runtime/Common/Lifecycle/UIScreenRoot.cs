using UnityEngine;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// 画面とダイアログの配置先となる Canvas を保持
    /// </summary>
    public sealed class UIScreenRoot : MonoBehaviour {
        [SerializeField]
        private Canvas _canvas;

        /// <summary>画面の配置先となる Canvas</summary>
        internal Canvas Canvas => _canvas;

    }
}
