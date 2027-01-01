using UnityEngine;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// 画面とダイアログの配置先となる Canvas を保持
    /// </summary>
    public sealed class UIScreenRoot : MonoBehaviour {
        [SerializeField]
        private Canvas _canvas;
        [SerializeField]
        private Canvas _backgroundCanvas;

        /// <summary>画面の配置先となる Canvas</summary>
        public Canvas Canvas => _canvas;
        /// <summary>3D より背面に表示する Canvas</summary>
        public Canvas BackgroundCanvas => _backgroundCanvas;

        /// <summary>
        /// 背景用 Canvas の描画カメラを設定する
        /// </summary>
        /// <param name="camera">背景を描画するカメラ。未表示の場合は null</param>
        public void SetBackgroundCamera(Camera camera) {
            if (_backgroundCanvas != null) {
                _backgroundCanvas.worldCamera = camera;
                _backgroundCanvas.enabled = camera != null;
            }
        }
    }
}
