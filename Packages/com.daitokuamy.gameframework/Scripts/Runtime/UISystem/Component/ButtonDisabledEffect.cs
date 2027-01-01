using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// ボタンの操作可否に応じた表示や演出
    /// </summary>
    public abstract class ButtonDisabledEffect : MonoBehaviour {
        /// <summary>
        /// 操作不可時の演出を適用または解除
        /// </summary>
        /// <param name="disabled">操作不可か</param>
        public abstract void SetDisabled(bool disabled);
    }
}
