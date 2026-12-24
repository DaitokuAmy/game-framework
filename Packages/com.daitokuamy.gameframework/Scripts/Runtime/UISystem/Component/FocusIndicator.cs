using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// 選択中の UI 項目にフォーカスを示す装飾を表示する
    /// </summary>
    public sealed class FocusIndicator : FocusEffect {
        [SerializeField, Tooltip("この項目にフォーカスがある間に表示する装飾")]
        private GameObject _indicator;

        /// <inheritdoc/>
        protected override void ApplyFocus(bool focused) {
            _indicator.SetActive(focused);
        }
    }
}
