using UnityEngine;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// ギズモ描画イベントを提供するためのクラス
    /// </summary>
    [AddComponentMenu(""), DisallowMultipleComponent]
    public sealed class GizmoDispatcher : MonoBehaviour {
        private readonly ObservableEvent _drawGizmosEvent = new();
        private readonly ObservableEvent _drawGizmosSelectedEvent = new();

        /// <summary>ギズモ描画通知</summary>
        public IReadOnlyObservableEvent DrawGizmosEvent => _drawGizmosEvent;
        /// <summary>選択中ギズモ描画通知</summary>
        public IReadOnlyObservableEvent DrawGizmosSelectedEvent => _drawGizmosSelectedEvent;

        /// <summary>
        /// ギズモ描画(選択中)
        /// </summary>
        private void OnDrawGizmosSelected() {
            _drawGizmosSelectedEvent.Invoke();
        }

        /// <summary>
        /// ギズモ描画
        /// </summary>
        private void OnDrawGizmos() {
            _drawGizmosEvent.Invoke();
        }
    }
}
