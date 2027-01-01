using System.Collections.Generic;
using GameFramework;
using GameFramework.UISystem;
using R3;
using R3.Triggers;
using SampleGameEngine;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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
        [SerializeField, Tooltip("作戦説明のスクロール領域")]
        private ScrollRect _descriptionScroll;
        [SerializeField, Tooltip("詳細欄のサムネイル")]
        private RawImage _thumbnail;
        [SerializeField, Tooltip("サムネイルのアスペクト比を維持する設定")]
        private AspectRatioFitter _thumbnailAspect;
        [SerializeField, Tooltip("サムネイルの読み込み状態")]
        private TextMeshProUGUI _thumbnailStatus;

        private readonly List<ButtonUIView> _rows = new();
        private readonly ObservableEvent<int> _focusedIndexEvent = new();
        private readonly ObservableEvent<int> _selectedIndexEvent = new();
        private DisposableScope _missionRowScope;
        private Texture _fallbackThumbnail;

        /// <summary>項目にフォーカスしたときの通知</summary>
        public IReadOnlyObservableEvent<int> FocusedIndexEvent => _focusedIndexEvent;
        /// <summary>項目を決定したときの通知</summary>
        public IReadOnlyObservableEvent<int> SelectedIndexEvent => _selectedIndexEvent;

        /// <summary>
        /// ミッション選択の表示状態を画面にバインドする
        /// </summary>
        /// <param name="viewModel">画面が購読する表示状態</param>
        /// <param name="scope">購読を維持するスコープ</param>
        public void Bind(ISortieMissionSelectViewModel viewModel, IScope scope) {
            viewModel.MissionList.Subscribe(list => SetMissions(list.Names, list.InitialIndex)).RegisterTo(scope);
            viewModel.SelectedMissionIndex.Subscribe(index => {
                if (index >= 0) {
                    var button = _rows[index].GetComponentInChildren<Button>();
                    DefaultFocus = button;
                    button.Select();
                }
            }).RegisterTo(scope);
            viewModel.MissionPreview.Subscribe(preview => SetPreview(preview.Heading, preview.Description, preview.Thumbnail, preview.IsLoading)).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            base.InitializeInternal(scope);
            _fallbackThumbnail = _thumbnail.texture;
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            ReleaseMissionRowSubscriptions();
            base.DisposeInternal();
        }

        /// <inheritdoc/>
        protected override void UpdateInternal(float deltaTime) {
            base.UpdateInternal(deltaTime);
            if (!IsActivated) {
                return;
            }

            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            var pageUp = keyboard?.pageUpKey.wasPressedThisFrame == true || gamepad?.leftShoulder.wasPressedThisFrame == true;
            var pageDown = keyboard?.pageDownKey.wasPressedThisFrame == true || gamepad?.rightShoulder.wasPressedThisFrame == true;
            if (pageUp == pageDown) {
                return;
            }

            var viewportHeight = _descriptionScroll.viewport.rect.height;
            var scrollableHeight = _descriptionScroll.content.rect.height - viewportHeight;
            if (scrollableHeight <= 0f) {
                return;
            }

            var distance = pageUp ? viewportHeight : -viewportHeight;
            _descriptionScroll.StopMovement();
            _descriptionScroll.verticalNormalizedPosition =
                Mathf.Clamp01(_descriptionScroll.verticalNormalizedPosition + distance / scrollableHeight);
        }

        /// <summary>
        /// 表示するミッション名と行のイベントを設定する
        /// </summary>
        /// <param name="names">テーブル順のミッション名</param>
        /// <param name="initialIndex">初期フォーカスのインデックス。項目がなければ負数</param>
        private void SetMissions(IReadOnlyList<string> names, int initialIndex) {
            ReleaseMissionRowSubscriptions();
            foreach (var row in _rows) {
                row.gameObject.SetActive(false);
                ((System.IDisposable)row).Dispose();
                Destroy(row.gameObject);
            }

            _rows.Clear();
            var rowScope = _missionRowScope = new DisposableScope();
            _scroll.verticalNormalizedPosition = 1f;
            for (var i = 0; i < names.Count; i++) {
                var index = i;
                var row = InstantiateView(_rowTemplate, _scroll.content);
                row.name = $"MissionRow_{i + 1:00}";
                row.Text = $"{i + 1:00}   {names[i]}";
                row.gameObject.SetActive(true);
                _rows.Add(row);

                var button = row.GetComponentInChildren<Button>();
                row.ClickedSubject.Subscribe(_ => _selectedIndexEvent.Invoke(index)).RegisterTo(rowScope);
                button.OnSelectAsObservable().Subscribe(_ => {
                    KeepRowVisible((RectTransform)row.transform);
                    _focusedIndexEvent.Invoke(index);
                }).RegisterTo(rowScope);
            }
            DefaultFocus = initialIndex >= 0 ? _rows[initialIndex].GetComponentInChildren<Button>(true) : null;
        }

        /// <summary>
        /// 現在のミッション行の入力購読を解除する
        /// </summary>
        private void ReleaseMissionRowSubscriptions() {
            _missionRowScope?.Dispose();
            _missionRowScope = null;
        }

        /// <summary>
        /// ミッションの詳細とサムネイルを反映する
        /// </summary>
        /// <param name="heading">表示名</param>
        /// <param name="description">作戦説明</param>
        /// <param name="texture">表示する画像。null の場合は共通プレビュー</param>
        /// <param name="isLoading">画像を読み込み中かどうか</param>
        private void SetPreview(string heading, string description, Texture2D texture, bool isLoading) {
            var resetDescription = isLoading || _heading.text != heading || _description.text != description;
            _heading.text = heading;
            if (resetDescription) {
                _description.text = description;
                LayoutRebuilder.ForceRebuildLayoutImmediate(_descriptionScroll.content);
                _descriptionScroll.StopMovement();
                _descriptionScroll.verticalNormalizedPosition = 1f;
            }

            _thumbnail.enabled = !isLoading;
            _thumbnailStatus.gameObject.SetActive(isLoading);
            var preview = texture != null ? texture : _fallbackThumbnail;
            _thumbnail.texture = preview;
            if (preview != null) {
                _thumbnailAspect.aspectRatio = (float)preview.width / preview.height;
            }
        }

        /// <summary>
        /// フォーカスした行が表示領域へ収まるようスクロールする
        /// </summary>
        /// <param name="row">フォーカスした行</param>
        private void KeepRowVisible(RectTransform row) {
            Canvas.ForceUpdateCanvases();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_scroll.viewport, row);
            var viewport = _scroll.viewport.rect;
            var offset = bounds.max.y > viewport.yMax ? viewport.yMax - bounds.max.y : Mathf.Max(0f, viewport.yMin - bounds.min.y);
            _scroll.content.anchoredPosition += Vector2.up * offset;
        }
    }
}
