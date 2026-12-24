using UnityEngine;
using UnityEngine.EventSystems;

namespace SampleGameEngine {
    /// <summary>
    /// 選択中の UI 項目にフォーカスを示す装飾を表示する
    /// </summary>
    public sealed class FocusIndicator : MonoBehaviour, ISelectHandler, IDeselectHandler {
        [SerializeField, Tooltip("この項目にフォーカスがある間に表示する装飾")]
        private GameObject _indicator;

        /// <summary>
        /// 選択状態に合わせて装飾の初期表示を更新する
        /// </summary>
        private void OnEnable() {
            var eventSystem = EventSystem.current;
            _indicator.SetActive(eventSystem != null && eventSystem.currentSelectedGameObject == gameObject);
        }

        /// <summary>
        /// 装飾の表示を解除する
        /// </summary>
        private void OnDisable() {
            _indicator.SetActive(false);
        }

        /// <inheritdoc/>
        void ISelectHandler.OnSelect(BaseEventData eventData) {
            _indicator.SetActive(true);
        }

        /// <inheritdoc/>
        void IDeselectHandler.OnDeselect(BaseEventData eventData) {
            _indicator.SetActive(false);
        }
    }
}
