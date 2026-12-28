using System.Collections.Generic;
using GameFramework;
using R3;
using R3.Triggers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// 装備できる武器の一覧と選択中の武器の性能を表示する
    /// </summary>
    public sealed class SortieWeaponSelectUIScreen : SortieRoleInformationUIScreen {
        private readonly List<Button> _rows = new();
        private readonly List<Image> _focusAccents = new();
        private readonly ObservableEvent<int> _weaponFocusedEvent = new();
        private readonly ObservableEvent<int> _weaponConfirmedEvent = new();

        private RectTransform _list;
        private ScrollRect _scroll;
        private int _selectedIndex;

        /// <summary>フォーカスを移した武器の行番号</summary>
        public IReadOnlyObservableEvent<int> WeaponFocusedEvent => _weaponFocusedEvent;
        /// <summary>決定された武器の行番号</summary>
        public IReadOnlyObservableEvent<int> WeaponConfirmedEvent => _weaponConfirmedEvent;

        /// <summary>
        /// 装備可能な武器の一覧と初期フォーカスを表示する
        /// </summary>
        /// <param name="names">装備中の表示を含む武器名</param>
        /// <param name="selectedIndex">最初に選択する行番号</param>
        public void ShowWeapons(IReadOnlyList<string> names, int selectedIndex) {
            if (_list == null) {
                CreateList();
            }
            foreach (var row in _rows) {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            _rows.Clear();
            _focusAccents.Clear();
            RoleNameText.text = "武器変更";
            _list.sizeDelta = new Vector2(0, names.Count * 54);
            for (var i = 0; i < names.Count; i++) {
                var row = Instantiate(ConfirmButton, _list);
                row.gameObject.SetActive(true);
                var rect = (RectTransform)row.transform;
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 1);
                rect.sizeDelta = new Vector2(-16, 46);
                rect.anchoredPosition = new Vector2(0, -i * 54);
                row.GetComponentInChildren<TMP_Text>().text = names[i];
                _rows.Add(row);
                _focusAccents.Add(CreateFocusAccent(rect));
            }
            for (var i = 0; i < _rows.Count; i++) {
                _rows[i].navigation = new Navigation {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? _rows[i - 1] : null,
                    selectOnDown = i < _rows.Count - 1 ? _rows[i + 1] : null
                };
            }
            _selectedIndex = selectedIndex;
            DefaultFocus = selectedIndex >= 0 ? _rows[selectedIndex] : null;
        }

        /// <summary>
        /// 選択中の武器の性能と保存状態を表示する
        /// </summary>
        /// <param name="details">性能と現在装備との差</param>
        /// <param name="status">案内またはエラー</param>
        /// <param name="saving">保存中か</param>
        public void ShowDetails(string details, string status, bool saving) {
            DescriptionText.text = details;
            StatusText.text = status;
            foreach (var row in _rows) {
                row.interactable = !saving;
            }
            if (!saving && _selectedIndex >= 0) {
                DefaultFocus = _rows[_selectedIndex];
                TryFocusDefault();
            }
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            for (var i = 0; i < _rows.Count; i++) {
                var index = i;
                var row = _rows[i];
                row.OnSelectAsObservable().TakeUntil(scope).Subscribe(_ => {
                    _focusAccents[index].enabled = true;
                    Select(index);
                });
                row.OnDeselectAsObservable().TakeUntil(scope).Subscribe(_ => _focusAccents[index].enabled = false);
                row.OnClickAsObservable().TakeUntil(scope).Subscribe(_ => _weaponConfirmedEvent.Invoke(index));
            }
        }

        /// <summary>
        /// 選択した武器を通知する
        /// </summary>
        /// <param name="index">武器の行番号</param>
        private void Select(int index) {
            _selectedIndex = index;
            if (_list.rect.height > ((RectTransform)_scroll.transform).rect.height && _rows.Count > 1) {
                _scroll.verticalNormalizedPosition = 1 - (float)index / (_rows.Count - 1);
            }
            _weaponFocusedEvent.Invoke(index);
        }

        /// <summary>
        /// 武器の行を表示するスクロール領域を作る
        /// </summary>
        private void CreateList() {
            var viewport = new GameObject("Weapons", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            var bounds = (RectTransform)viewport.transform;
            Place(bounds, new Vector2(0.72f, 0.56f), new Vector2(0.97f, 0.80f));
            viewport.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.14f, 0.9f);
            _list = new GameObject("Weapon Rows", typeof(RectTransform)).GetComponent<RectTransform>();
            _list.SetParent(bounds, false);
            _list.anchorMin = new Vector2(0, 1);
            _list.anchorMax = Vector2.one;
            _list.pivot = new Vector2(0.5f, 1);
            _list.anchoredPosition = Vector2.zero;
            _scroll = viewport.GetComponent<ScrollRect>();
            _scroll.viewport = bounds;
            _scroll.content = _list;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;

            var oldPanel = ConfirmButton.transform.parent.gameObject;
            var details = new GameObject("Weapon Details", typeof(RectTransform), typeof(Image));
            Place((RectTransform)details.transform, new Vector2(0.72f, 0.24f), new Vector2(0.97f, 0.54f));
            details.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.14f, 0.92f);
            Place(RoleNameText.rectTransform, new Vector2(0.72f, 0.81f), new Vector2(0.97f, 0.90f));
            Place(DescriptionText.rectTransform, new Vector2(0.735f, 0.25f), new Vector2(0.955f, 0.52f));
            Place(StatusText.rectTransform, new Vector2(0.72f, 0.09f), new Vector2(0.97f, 0.15f));
            oldPanel.SetActive(false);
        }

        /// <summary>
        /// 一覧のフォーカスを示す黄色い縦線を作る
        /// </summary>
        /// <param name="row">武器行の表示領域</param>
        private static Image CreateFocusAccent(RectTransform row) {
            var bar = new GameObject("Focus Accent", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)bar.transform;
            rect.SetParent(row, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.up;
            rect.pivot = new Vector2(0, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(5, 0);
            var graphic = bar.GetComponent<Image>();
            graphic.raycastTarget = false;
            graphic.color = new Color(1, 0.76f, 0.32f);
            graphic.enabled = false;
            return graphic;
        }

        /// <summary>
        /// 武器編集画面上の領域を設定する
        /// </summary>
        /// <param name="rect">配置する要素</param>
        /// <param name="min">領域の左下</param>
        /// <param name="max">領域の右上</param>
        private void Place(RectTransform rect, Vector2 min, Vector2 max) {
            rect.SetParent(transform, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
