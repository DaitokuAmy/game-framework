using TMPro;
using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// TMP_Text に文字単位の 4 隅グラデーションを適用する
    /// </summary>
    [ExecuteAlways]
    [AddComponentMenu("LPFramework/UI/UITmpTextCornersGradient")]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class UITmpTextCornersGradient : MonoBehaviour {
        [SerializeField, Tooltip("左上の色")]
        private Color _topLeftColor = Color.white;

        [SerializeField, Tooltip("右上の色")]
        private Color _topRightColor = Color.white;

        [SerializeField, Tooltip("右下の色")]
        private Color _bottomRightColor = Color.white;

        [SerializeField, Tooltip("左下の色")]
        private Color _bottomLeftColor = Color.white;

        private TMP_Text _tmpText;

        /// <summary>左上色</summary>
        public Color TopLeftColor {
            get => _topLeftColor;
            set {
                if (_topLeftColor == value) {
                    return;
                }

                _topLeftColor = value;
                Refresh();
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
                Refresh();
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
                Refresh();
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
                Refresh();
            }
        }

        /// <summary>対象 TMP_Text</summary>
        private TMP_Text TmpText {
            get {
                if (_tmpText == null) {
                    _tmpText = GetComponent<TMP_Text>();
                }

                return _tmpText;
            }
        }

        /// <summary>
        /// アクティブ時にイベント購読を開始する
        /// </summary>
        private void OnEnable() {
            TmpText.OnPreRenderText -= ApplyGradient;
            TmpText.OnPreRenderText += ApplyGradient;
            Refresh();
        }

        /// <summary>
        /// 非アクティブ時にイベント購読を解除する
        /// </summary>
        private void OnDisable() {
            if (_tmpText != null) {
                _tmpText.OnPreRenderText -= ApplyGradient;
                Refresh(true);
            }
        }

        /// <summary>
        /// 値変更時に描画更新を要求する
        /// </summary>
        private void OnValidate() {
            Refresh();
        }

        /// <summary>
        /// 文字ごとの頂点色へグラデーションを反映する
        /// </summary>
        /// <param name="textInfo">TMP の文字情報</param>
        private void ApplyGradient(TMP_TextInfo textInfo) {
            for (var i = 0; i < textInfo.characterCount; i++) {
                var characterInfo = textInfo.characterInfo[i];
                if (!characterInfo.isVisible) {
                    continue;
                }

                var materialIndex = characterInfo.materialReferenceIndex;
                var vertexIndex = characterInfo.vertexIndex;
                var colors = textInfo.meshInfo[materialIndex].colors32;
                if (colors == null || vertexIndex + 3 >= colors.Length) {
                    continue;
                }

                for (var j = 0; j < 4; j++) {
                    var normalizedPosition = UIGradientUtility.GetTmpTextNormalizedPosition(j);
                    colors[vertexIndex + j] = UIGradientUtility.MultiplyColor(colors[vertexIndex + j], UIGradientUtility.Bilerp(_bottomLeftColor, _bottomRightColor, _topLeftColor, _topRightColor, normalizedPosition));
                }
            }
        }

        /// <summary>
        /// TMP の再描画を要求する
        /// </summary>
        /// <param name="forceImmediate">即時にメッシュ再生成を行うか</param>
        private void Refresh(bool forceImmediate = false) {
            if (_tmpText == null && !TryGetComponent<TMP_Text>(out _tmpText)) {
                return;
            }

            _tmpText.SetVerticesDirty();
            if (forceImmediate || !Application.isPlaying) {
                _tmpText.ForceMeshUpdate(true);
            }
        }
    }
}
