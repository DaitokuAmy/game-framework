using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>
    /// 配下の選択項目を位置関係に基づいてつなぐ
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SelectableNavigationGroup : MonoBehaviour {
        /// <summary>
        /// グループ座標での選択項目の範囲
        /// </summary>
        private readonly struct Item {
            /// <summary>選択項目</summary>
            public Selectable Selectable { get; }
            /// <summary>グループ座標での矩形</summary>
            public Rect Bounds { get; }

            /// <summary>
            /// 選択項目とその矩形を保持する
            /// </summary>
            /// <param name="selectable">選択項目</param>
            /// <param name="bounds">グループ座標での矩形</param>
            public Item(Selectable selectable, Rect bounds) {
                Selectable = selectable;
                Bounds = bounds;
            }
        }

        [SerializeField, Tooltip("左右の端で反対側へ移動するか")]
        private bool _wrapHorizontal;
        [SerializeField, Tooltip("上下の端で反対側へ移動するか")]
        private bool _wrapVertical;

        private readonly Dictionary<Selectable, Navigation> _originalNavigation = new();
        private readonly List<Selectable> _released = new();
        private readonly List<Item> _items = new();
        private readonly Vector3[] _corners = new Vector3[4];

        private bool _started;

        /// <summary>左右の端で反対側へ移動するか</summary>
        public bool WrapHorizontal {
            get => _wrapHorizontal;
            set => _wrapHorizontal = value;
        }
        /// <summary>上下の端で反対側へ移動するか</summary>
        public bool WrapVertical {
            get => _wrapVertical;
            set => _wrapVertical = value;
        }

        /// <summary>
        /// 再有効化時にナビゲーションを組み直す
        /// </summary>
        private void OnEnable() {
            if (_started) {
                Refresh();
            }
        }

        /// <summary>
        /// 項目の初期配置に合わせて移動先を設定する
        /// </summary>
        private void Start() {
            _started = true;
            Refresh();
        }

        /// <summary>
        /// グループの管理を終了し、元のナビゲーション設定を復元する
        /// </summary>
        private void OnDisable() {
            foreach (var entry in _originalNavigation) {
                if (entry.Key != null) {
                    entry.Key.navigation = entry.Value;
                }
            }

            _originalNavigation.Clear();
            _items.Clear();
        }

        /// <summary>
        /// 配下の項目を再検索し、現在の位置と操作可否から移動先を設定する
        /// </summary>
        /// <remarks>項目を追加、削除、再配置した場合や、操作可否が変わった場合に呼ぶ。管理前に Navigation が None の項目は対象から外す</remarks>
        public void Refresh() {
            if (!isActiveAndEnabled) {
                return;
            }

            Canvas.ForceUpdateCanvases();
            ReleaseRemovedItems();
            _items.Clear();
            foreach (var selectable in GetComponentsInChildren<Selectable>(true)) {
                if (selectable.GetComponentInParent<SelectableNavigationGroup>(true) != this ||
                    (!_originalNavigation.ContainsKey(selectable) && selectable.navigation.mode == Navigation.Mode.None)) {
                    continue;
                }

                _originalNavigation.TryAdd(selectable, selectable.navigation);
                if (selectable.isActiveAndEnabled && selectable.IsInteractable() && selectable.transform is RectTransform rectTransform) {
                    _items.Add(new Item(selectable, GetBounds(rectTransform)));
                }
                else {
                    selectable.navigation = new Navigation { mode = Navigation.Mode.Explicit };
                }
            }

            foreach (var item in _items) {
                var slider = item.Selectable as Slider;
                var usesHorizontal = slider != null && (slider.direction == Slider.Direction.LeftToRight || slider.direction == Slider.Direction.RightToLeft);
                var usesVertical = slider != null && !usesHorizontal;
                item.Selectable.navigation = new Navigation {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = usesHorizontal ? null : FindNeighbor(item, 0, -1, _wrapHorizontal),
                    selectOnRight = usesHorizontal ? null : FindNeighbor(item, 0, 1, _wrapHorizontal),
                    selectOnDown = usesVertical ? null : FindNeighbor(item, 1, -1, _wrapVertical),
                    selectOnUp = usesVertical ? null : FindNeighbor(item, 1, 1, _wrapVertical),
                };
            }
        }

        /// <summary>
        /// このグループの管理から外れた項目の設定を復元する
        /// </summary>
        private void ReleaseRemovedItems() {
            foreach (var entry in _originalNavigation) {
                var selectable = entry.Key;
                if (selectable == null) {
                    _released.Add(selectable);
                }
                else if (selectable.GetComponentInParent<SelectableNavigationGroup>(true) != this) {
                    selectable.navigation = entry.Value;
                    _released.Add(selectable);
                }
            }

            foreach (var selectable in _released) {
                _originalNavigation.Remove(selectable);
            }

            _released.Clear();
        }

        /// <summary>
        /// 選択項目の矩形をグループ座標に変換する
        /// </summary>
        /// <param name="rectTransform">選択項目の矩形</param>
        /// <returns>グループ座標での外接矩形</returns>
        private Rect GetBounds(RectTransform rectTransform) {
            rectTransform.GetWorldCorners(_corners);
            var minimum = (Vector2)transform.InverseTransformPoint(_corners[0]);
            var maximum = minimum;
            for (var i = 1; i < _corners.Length; i++) {
                var point = (Vector2)transform.InverseTransformPoint(_corners[i]);
                minimum = Vector2.Min(minimum, point);
                maximum = Vector2.Max(maximum, point);
            }

            return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
        }

        /// <summary>
        /// 指定方向の移動先を検索し、必要に応じて反対端へ折り返す
        /// </summary>
        /// <param name="source">移動元の項目</param>
        /// <param name="axis">移動軸。水平は 0、垂直は 1</param>
        /// <param name="direction">移動方向。正方向は 1、負方向は -1</param>
        /// <param name="wrap">端で反対側へ移動するか</param>
        /// <returns>移動先。候補がない場合は null</returns>
        private Selectable FindNeighbor(Item source, int axis, int direction, bool wrap) {
            var crossAxis = 1 - axis;
            var bestGap = float.PositiveInfinity;
            var bestDistance = float.PositiveInfinity;
            var wrapGap = float.PositiveInfinity;
            var wrapOffset = 0.0f;
            var wrapAlignment = float.PositiveInfinity;
            Selectable best = null;
            Selectable wrapped = null;

            foreach (var candidate in _items) {
                if (candidate.Selectable == source.Selectable) {
                    continue;
                }

                var delta = candidate.Bounds.center - source.Bounds.center;
                var offset = delta[axis] * direction;
                var gap = Mathf.Max(0.0f,
                    Mathf.Max(source.Bounds.min[crossAxis] - candidate.Bounds.max[crossAxis],
                        candidate.Bounds.min[crossAxis] - source.Bounds.max[crossAxis]));
                if (offset > 0.0f) {
                    var distance = delta.sqrMagnitude;
                    if (gap < bestGap || (gap == bestGap && distance < bestDistance)) {
                        best = candidate.Selectable;
                        bestGap = gap;
                        bestDistance = distance;
                    }
                }
                else if (wrap && offset < 0.0f) {
                    var alignment = Mathf.Abs(delta[crossAxis]);
                    if (gap < wrapGap || (gap == wrapGap && (offset < wrapOffset || (offset == wrapOffset && alignment < wrapAlignment)))) {
                        wrapped = candidate.Selectable;
                        wrapGap = gap;
                        wrapOffset = offset;
                        wrapAlignment = alignment;
                    }
                }
            }

            return best != null ? best : wrapped;
        }
    }
}
