using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>
    /// uGUI の Graphic に 2 色グラデーションを適用する
    /// </summary>
    [AddComponentMenu("LPFramework/UI/UIGradient")]
    public sealed class UIGradient : BaseMeshEffect {
        [SerializeField, Tooltip("グラデーション上端側の色")]
        private Color _startColor = Color.white;

        [SerializeField, Tooltip("グラデーション下端側の色")]
        private Color _endColor = Color.white;

        [SerializeField, Tooltip("グラデーション角度")]
        [Range(-180.0f, 180.0f)]
        private float _angle;

        [SerializeField, Tooltip("Rect の縦横比を無視するか")]
        private bool _ignoreAspectRatio = true;

        /// <summary>グラデーション開始色</summary>
        public Color StartColor {
            get => _startColor;
            set {
                if (_startColor == value) {
                    return;
                }

                _startColor = value;
                SetVerticesDirty();
            }
        }

        /// <summary>グラデーション終了色</summary>
        public Color EndColor {
            get => _endColor;
            set {
                if (_endColor == value) {
                    return;
                }

                _endColor = value;
                SetVerticesDirty();
            }
        }

        /// <summary>グラデーション角度</summary>
        public float Angle {
            get => _angle;
            set {
                if (Mathf.Approximately(_angle, value)) {
                    return;
                }

                _angle = value;
                SetVerticesDirty();
            }
        }

        /// <summary>アスペクト比補正を無効化するか</summary>
        public bool IgnoreAspectRatio {
            get => _ignoreAspectRatio;
            set {
                if (_ignoreAspectRatio == value) {
                    return;
                }

                _ignoreAspectRatio = value;
                SetVerticesDirty();
            }
        }

        /// <inheritdoc/>
        public override void ModifyMesh(VertexHelper vertexHelper) {
            if (!IsActive() || vertexHelper.currentVertCount == 0 || graphic == null) {
                return;
            }

            var rect = graphic.rectTransform.rect;
            if (Mathf.Approximately(rect.width, 0.0f) || Mathf.Approximately(rect.height, 0.0f)) {
                return;
            }

            var direction = UIGradientUtility.RotationDirection(_angle);
            if (!_ignoreAspectRatio) {
                direction = UIGradientUtility.CompensateAspectRatio(rect, direction);
            }

            var localPositionMatrix = UIGradientUtility.CreateLocalPositionMatrix(rect, direction);
            var vertex = default(UIVertex);
            for (var i = 0; i < vertexHelper.currentVertCount; i++) {
                vertexHelper.PopulateUIVertex(ref vertex, i);
                var normalizedPosition = localPositionMatrix * (Vector2)vertex.position;
                vertex.color *= Color.Lerp(_endColor, _startColor, normalizedPosition.y);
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
