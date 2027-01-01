using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>
    /// uGUI の Text に文字単位の 4 隅グラデーションを適用する
    /// </summary>
    [AddComponentMenu("LPFramework/UI/UITextCornersGradient")]
    [RequireComponent(typeof(Text))]
    public sealed class UITextCornersGradient : BaseMeshEffect {
        [SerializeField, Tooltip("左上の色")]
        private Color _topLeftColor = Color.white;

        [SerializeField, Tooltip("右上の色")]
        private Color _topRightColor = Color.white;

        [SerializeField, Tooltip("右下の色")]
        private Color _bottomRightColor = Color.white;

        [SerializeField, Tooltip("左下の色")]
        private Color _bottomLeftColor = Color.white;

        /// <summary>左上色</summary>
        public Color TopLeftColor {
            get => _topLeftColor;
            set {
                if (_topLeftColor == value) {
                    return;
                }

                _topLeftColor = value;
                SetVerticesDirty();
            }
        }

        /// <summary>右上色</summary>
        public Color TopRightColor {
            get => _topRightColor;
            set {
                if (_topRightColor == value) {
                    return;
                }

                _topRightColor = value;
                SetVerticesDirty();
            }
        }

        /// <summary>右下色</summary>
        public Color BottomRightColor {
            get => _bottomRightColor;
            set {
                if (_bottomRightColor == value) {
                    return;
                }

                _bottomRightColor = value;
                SetVerticesDirty();
            }
        }

        /// <summary>左下色</summary>
        public Color BottomLeftColor {
            get => _bottomLeftColor;
            set {
                if (_bottomLeftColor == value) {
                    return;
                }

                _bottomLeftColor = value;
                SetVerticesDirty();
            }
        }

        /// <inheritdoc/>
        public override void ModifyMesh(VertexHelper vertexHelper) {
            if (!IsActive() || vertexHelper.currentVertCount == 0 || graphic == null) {
                return;
            }

            var vertex = default(UIVertex);
            for (var i = 0; i < vertexHelper.currentVertCount; i++) {
                vertexHelper.PopulateUIVertex(ref vertex, i);
                var normalizedPosition = UIGradientUtility.GetTextNormalizedPosition(i);
                vertex.color *= UIGradientUtility.Bilerp(_bottomLeftColor, _bottomRightColor, _topLeftColor, _topRightColor, normalizedPosition);
                vertexHelper.SetUIVertex(vertex, i);
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// 値変更時にメッシュ更新を要求する
        /// </summary>
        protected override void OnValidate() {
            base.OnValidate();
            SetVerticesDirty();
        }
#endif
        /// <summary>
        /// Graphic の頂点更新を要求する
        /// </summary>
        private void SetVerticesDirty() {
            if (graphic != null) {
                graphic.SetVerticesDirty();
            }
        }
    }
}
