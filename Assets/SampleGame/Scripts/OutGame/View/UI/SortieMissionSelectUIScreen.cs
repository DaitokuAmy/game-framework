using System.Collections.Generic;
using GameFramework;
using GameFramework.UISystem;
using R3;
using R3.Triggers;
using SampleGameEngine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// ミッション一覧と選択中のミッションの詳細を表示する
    /// </summary>
    public class SortieMissionSelectUIScreen : AnimatableUIScreen {
        [SerializeField, Tooltip("ミッション項目のテンプレート")]
        private ButtonUIView _rowTemplate;
        [SerializeField, Tooltip("ミッション一覧のスクロール領域")]
        private ScrollRect _scroll;
        [SerializeField, Tooltip("詳細欄のミッション名")]
        private TextMeshProUGUI _heading;
        [SerializeField, Tooltip("詳細欄の説明")]
        private TextMeshProUGUI _description;
        [SerializeField, Tooltip("詳細欄のサムネイル")]
        private RawImage _thumbnail;

        private readonly List<ButtonUIView> _rows = new();
        private readonly Subject<int> _focusedIndexSubject = new();
        private readonly Subject<int> _selectedIndexSubject = new();
        private Texture _fallbackThumbnail;

        /// <summary>項目にフォーカスしたときの通知</summary>
        public Observable<int> FocusedIndexSubject => _focusedIndexSubject;
        /// <summary>項目を決定したときの通知</summary>
        public Observable<int> SelectedIndexSubject => _selectedIndexSubject;

        /// <summary>
        /// 表示するミッション名と行のイベントを設定する
        /// </summary>
        /// <param name="names">テーブル順のミッション名</param>
        /// <param name="scope">行の購読を維持するスコープ</param>
        public void SetMissions(IReadOnlyList<string> names, IScope scope) {
            foreach (var row in _rows) {
                row.gameObject.SetActive(false);
                ((System.IDisposable)row).Dispose();
                Destroy(row.gameObject);
            }

            _rows.Clear();
            _scroll.verticalNormalizedPosition = 1f;
            for (var i = 0; i < names.Count; i++) {
                var index = i;
                var row = InstantiateView(_rowTemplate, _scroll.content);
                row.name = $"MissionRow_{i + 1:00}";
                row.Text = $"{i + 1:00}   {names[i]}";
                row.gameObject.SetActive(true);
                _rows.Add(row);

                var button = row.GetComponentInChildren<Button>();
                row.ClickedSubject.TakeUntil(scope).Subscribe(_ => _selectedIndexSubject.OnNext(index));
                button.OnPointerEnterAsObservable().TakeUntil(scope).Subscribe(_ => _focusedIndexSubject.OnNext(index));
                button.OnSelectAsObservable().TakeUntil(scope).Subscribe(_ => {
                    KeepRowVisible((RectTransform)row.transform);
                    _focusedIndexSubject.OnNext(index);
                });
            }
        }

        /// <summary>
        /// 指定した行へ入力フォーカスを移す
        /// </summary>
        /// <param name="index">行インデックス</param>
        public void FocusMission(int index) {
            _rows[index].GetComponentInChildren<Button>().Select();
        }

        /// <summary>
        /// 指定した行を初期選択先にする
        /// </summary>
        /// <param name="index">行インデックス</param>
        public void SetDefaultMissionFocus(int index) {
            DefaultFocus = _rows[index].GetComponentInChildren<Button>(true);
        }

        /// <summary>
        /// ミッションの表示名と説明を反映する
        /// </summary>
        /// <param name="heading">表示名</param>
        /// <param name="description">作戦説明</param>
        public void SetDetails(string heading, string description) {
            _heading.text = heading;
            _description.text = description;
            SetThumbnail(null);
        }

        /// <summary>
        /// サムネイルを差し替える
        /// </summary>
        /// <param name="texture">表示する画像。null の場合は共通プレビュー</param>
        public void SetThumbnail(Texture2D texture) {
            _thumbnail.texture = texture != null ? texture : _fallbackThumbnail;
        }

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            base.InitializeInternal(scope);
            _fallbackThumbnail = _thumbnail.texture;
            _focusedIndexSubject.RegisterTo(scope);
            _selectedIndexSubject.RegisterTo(scope);
        }

        private void KeepRowVisible(RectTransform row) {
            Canvas.ForceUpdateCanvases();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_scroll.viewport, row);
            var viewport = _scroll.viewport.rect;
            var offset = bounds.max.y > viewport.yMax ? viewport.yMax - bounds.max.y : Mathf.Max(0f, viewport.yMin - bounds.min.y);
            _scroll.content.anchoredPosition += Vector2.up * offset;
        }
    }
}
