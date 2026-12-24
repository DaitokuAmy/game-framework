// Copyright QualiArts, Inc.

using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>
    /// RectTransform の矩形を uGUI のポインター入力の判定領域として使う
    /// </summary>
    /// <remarks>描画用メッシュを生成せず、GraphicRaycaster からの判定を受け付ける</remarks>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RaycastTargetGraphic : Graphic {
        /// <inheritdoc/>
        public override Material materialForRendering => defaultGraphicMaterial;

        /// <summary>判定対象として登録し、CanvasRenderer に残った描画データを取り除く</summary>
        protected override void OnEnable() {
            base.OnEnable();
            canvasRenderer.Clear();
        }

        /// <summary>判定領域には描画用マテリアルを設定しない</summary>
        protected override void UpdateMaterial() {
        }

        /// <summary>判定領域には描画用メッシュを生成しない</summary>
        protected override void UpdateGeometry() {
        }
    }
}
