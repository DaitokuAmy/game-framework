using System;
using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>
    /// セーフエリア対応
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaPanel : MonoBehaviour {
        /// <summary>
        /// 適用対象の辺
        /// </summary>
        [Flags]
        private enum Edges {
            Left = 1 << 0,
            Right = 1 << 1,
            Bottom = 1 << 2,
            Top = 1 << 3
        }

        [SerializeField, Tooltip("適用対象の辺")]
        private Edges _edges = Edges.Left | Edges.Right | Edges.Top | Edges.Bottom;
        [SerializeField, Tooltip("最低保証するセーフエリア(左下)")]
        private Vector2 _allowedSafeAreaLeftDown;
        [SerializeField, Tooltip("最低保証するセーフエリア(右上)")]
        private Vector2 _allowedSafeAreaRightUp;

        // 計算用のCanvasScaler
        private CanvasScaler _canvasScaler;
        // 制御対象のRectTransform
        private RectTransform _rectTransform;
        private Canvas _canvas;
        private Vector2 _lastAnchorMin;
        private Vector2 _lastAnchorMax;
        // 更新フラグ
        private bool _dirty;

#if UNITY_EDITOR
        // RectTransformの操作を無効にするため
        private DrivenRectTransformTracker _rectTransformTracker = new();
#endif

        /// <summary>制御するRectTransform</summary>
        private RectTransform RectTransform {
            get {
                if (_rectTransform == null) {
                    _rectTransform = (RectTransform)transform;
                }

                return _rectTransform;
            }
        }
        /// <summary>計算に使うCanvasScaler</summary>
        private CanvasScaler CanvasScaler {
            get {
                if (_canvasScaler == null) {
                    _canvasScaler = GetComponentInParent<CanvasScaler>();
                }

                return _canvasScaler;
            }
        }

        /// <summary>
        /// スクリプト変更時処理
        /// </summary>
        private void OnValidate() {
            _dirty = true;
        }

        /// <summary>
        /// 更新処理
        /// </summary>
        private void Update() {
            Apply(_dirty);
        }

        /// <summary>
        /// アクティブ時処理
        /// </summary>
        private void OnEnable() {
            _dirty = true;
        }

        /// <summary>
        /// 親Transform変更時
        /// </summary>
        private void OnTransformParentChanged() {
            _canvasScaler = null;
            _canvas = null;
            _dirty = true;
        }

        /// <summary>レイアウトによる矩形の変化を次回の更新に反映する</summary>
        private void OnRectTransformDimensionsChange() {
            _dirty = true;
        }

        /// <summary>
        /// 非アクティブ時処理
        /// </summary>
        private void OnDisable() {
#if UNITY_EDITOR
            _rectTransformTracker.Clear();
#endif
        }

        /// <summary>
        /// 最低保証するSafeAreaのMarginを取得
        /// </summary>
        private void GetAllowedSafeArea(out Vector2 leftDown, out Vector2 rightUp) {
            var canvasScaler = CanvasScaler;
            if (canvasScaler == null) {
                leftDown = Vector2.zero;
                rightUp = Vector2.zero;
                return;
            }

            var scale = canvasScaler.transform.localScale.x;
            leftDown = _allowedSafeAreaLeftDown * scale;
            rightUp = _allowedSafeAreaRightUp * scale;
        }

        /// <summary>
        /// SafeAreaの反映
        /// </summary>
        private void Apply(bool force = false) {
            var safeArea = Screen.safeArea;
            var resolution = new Vector2Int(Screen.width, Screen.height);

            if (resolution.x == 0 || resolution.y == 0) {
                return;
            }

            GetAllowedSafeArea(out var leftDown, out var rightUp);
            
            var screenMin = Vector2.Max(safeArea.min, leftDown);
            var screenMax = Vector2.Min(safeArea.max, resolution - rightUp);
            var screenCenter = (screenMin + screenMax) * 0.5f;
            screenMin = Vector2.Min(screenMin, screenCenter);
            screenMax = Vector2.Max(screenMax, screenCenter);
            if (!TryGetSafeAnchors(screenMin, screenMax, resolution, out var anchorMin, out var anchorMax)) {
                return;
            }

            if ((_edges & Edges.Left) == 0) {
                anchorMin.x = 0.0f;
            }

            if ((_edges & Edges.Right) == 0) {
                anchorMax.x = 1.0f;
            }

            if ((_edges & Edges.Bottom) == 0) {
                anchorMin.y = 0.0f;
            }

            if ((_edges & Edges.Top) == 0) {
                anchorMax.y = 1.0f;
            }

            if (!force && _lastAnchorMin == anchorMin && _lastAnchorMax == anchorMax) {
                return;
            }

            var trans = RectTransform;
            trans.anchoredPosition = Vector2.zero;
            trans.sizeDelta = Vector2.zero;
            trans.anchorMin = anchorMin;
            trans.anchorMax = anchorMax;
            _lastAnchorMin = anchorMin;
            _lastAnchorMax = anchorMax;
            _dirty = false;
        }

        /// <summary>画面座標の安全領域を親の矩形内のアンカーへ変換する</summary>
        /// <param name="screenMin">安全領域の画面座標の左下</param>
        /// <param name="screenMax">安全領域の画面座標の右上</param>
        /// <param name="resolution">画面の解像度</param>
        /// <param name="anchorMin">親の矩形内の最小アンカー</param>
        /// <param name="anchorMax">親の矩形内の最大アンカー</param>
        /// <returns>安全領域を変換できた場合は true</returns>
        private bool TryGetSafeAnchors(Vector2 screenMin, Vector2 screenMax, Vector2Int resolution, out Vector2 anchorMin, out Vector2 anchorMax) {
            if (RectTransform.parent is not RectTransform parent) {
                anchorMin = Vector2.Scale(screenMin, new Vector2(1.0f / resolution.x, 1.0f / resolution.y));
                anchorMax = Vector2.Scale(screenMax, new Vector2(1.0f / resolution.x, 1.0f / resolution.y));
                return true;
            }

            if (_canvas == null) {
                _canvas = GetComponentInParent<Canvas>();
            }

            var canvas = _canvas != null ? _canvas.rootCanvas : null;
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var rect = parent.rect;
            anchorMin = Vector2.zero;
            anchorMax = Vector2.one;
            if (rect.width <= 0.0f || rect.height <= 0.0f ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenMin, camera, out var localMin) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenMax, camera, out var localMax)) {
                return false;
            }

            anchorMin = Rect.PointToNormalized(rect, Vector2.Min(localMin, localMax));
            anchorMax = Rect.PointToNormalized(rect, Vector2.Max(localMin, localMax));
            return true;
        }
    }
}
