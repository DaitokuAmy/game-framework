using UnityEngine;
using UnityEngine.EventSystems;

namespace GameFramework.UISystem {
    /// <summary>
    /// UI 項目の選択状態を表示や演出に反映する基底コンポーネント
    /// </summary>
    public abstract class FocusEffect : MonoBehaviour, ISelectHandler, IDeselectHandler {
        /// <summary>
        /// フォーカス状態を表示や演出に反映する
        /// </summary>
        /// <param name="focused">この項目にフォーカスがあるか</param>
        protected abstract void ApplyFocus(bool focused);

        /// <summary>
        /// 有効化時点の選択状態を反映する
        /// </summary>
        protected virtual void OnEnable() {
            var eventSystem = EventSystem.current;
            ApplyFocus(eventSystem != null && eventSystem.currentSelectedGameObject == gameObject);
        }

        /// <summary>
        /// 無効化時にフォーカスの表示を解除する
        /// </summary>
        protected virtual void OnDisable() {
            ApplyFocus(false);
        }

        /// <inheritdoc/>
        void ISelectHandler.OnSelect(BaseEventData eventData) {
            ApplyFocus(true);
        }

        /// <inheritdoc/>
        void IDeselectHandler.OnDeselect(BaseEventData eventData) {
            ApplyFocus(false);
        }
    }
}
