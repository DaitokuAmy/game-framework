using Unity.Cinemachine;
using UnityEngine;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// 出撃プレビュー用の実カメラとバーチャルカメラを保持する
    /// </summary>
    public sealed class SortieCameraActorView : MonoBehaviour {
        [SerializeField]
        private Camera _camera;
        [SerializeField]
        private CinemachineCamera[] _shots;

        /// <summary>背景 Canvas とキャラクターを描画するカメラ</summary>
        public Camera Camera => _camera;

        /// <summary>
        /// 選択したカメラを優先して撮影する
        /// </summary>
        /// <param name="index">構図の登録順</param>
        public void SelectShot(int index) {
            for (var i = 0; i < _shots.Length; i++) {
                _shots[i].Priority = i == index ? 20 : 0;
            }
        }
    }
}
