using TMPro;
using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// TMP_Text に文字単位の 2 色グラデーションを適用する
    /// </summary>
    [ExecuteAlways]
    [AddComponentMenu("LPFramework/UI/UITmpTextGradient")]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class UITmpTextGradient : MonoBehaviour {
        [SerializeField, Tooltip("グラデーション上端側の色")]
        private Color _startColor = Color.white;

        [SerializeField, Tooltip("グラデーション下端側の色")]
        private Color _endColor = Color.white;

        [SerializeField, Tooltip("グラデーション角度")]
        [Range(-180.0f, 180.0f)]
        private float _angle;

        private TMP_Text _tmpText;

        /// <summary>グラデーション開始色</summary>
        public Color StartColor {
            get => _startColor;
            set {
                if (_startColor == value) {
                    return;
                }

                _startColor = value;
                Refresh();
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
                Refresh();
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
            var direction = UIGradientUtility.RotationDirection(_angle);
            var localPositionMatrix = UIGradientUtility.CreateLocalPositionMatrix(new Rect(0.0f, 0.0f, 1.0f, 1.0f), direction);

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
                    var localPosition = localPositionMatrix * normalizedPosition;
                    colors[vertexIndex + j] = UIGradientUtility.MultiplyColor(colors[vertexIndex + j], Color.Lerp(_endColor, _startColor, localPosition.y));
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
