using System.Collections.Generic;
using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGameEngine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.View {
    /// <summary>
    /// 汎用選択用ダイアログ
    /// </summary>
    public class SelectionUIScreen : AnimatableUIScreen {
        /// <summary>選択せずに閉じた場合の結果</summary>
        private const int CanceledIndex = -1;

        [SerializeField, Tooltip("タイトル設定用テキスト")]
        private TextMeshProUGUI _titleText;
        [SerializeField, Tooltip("項目ボタン用のボタンテンプレート")]
        private ButtonUIView _templateItemButtonView;
        [SerializeField, Tooltip("Closeボタン用のView")]
        private ButtonUIView _closeButtonView;

        private readonly ObservableEvent<int> _selectedIndexEvent = new();

        private UIViewPool<ButtonUIView> _viewPool;

        /// <summary>選択した項目のインデックスを通知</summary>
        public IReadOnlyObservableEvent<int> SelectedIndexEvent => _selectedIndexEvent;

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            base.InitializeInternal(scope);

            _viewPool = new UIViewPool<ButtonUIView>(_templateItemButtonView, template => InstantiateView(template, template.transform.parent))
                .RegisterTo(scope);
        }

        /// <summary>
        /// アクティブ時処理
        /// </summary>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);

            // ボタンの監視
            _closeButtonView.ClickedSubject
                .TakeUntil(scope)
                .Subscribe(_ => _selectedIndexEvent.Invoke(CanceledIndex));
        }

        /// <summary>
        /// 初期化処理
        /// </summary>
        /// <param name="title">タイトル</param>
        /// <param name="itemLabels">内容</param>
        /// <param name="closeText">閉じるボタンの表示テキスト</param>
        public void Setup(string title, IReadOnlyList<string> itemLabels, string closeText) {
            SetText(_titleText, title);
            SetText(_closeButtonView, closeText);
            DefaultFocus = _closeButtonView.gameObject.activeSelf ? _closeButtonView.GetComponentInChildren<Button>(true) : null;

            // 項目の初期化
            _viewPool.Clear();
            for (var i = 0; i < itemLabels.Count; i++) {
                var label = itemLabels[i];
                var view = _viewPool.Get((v, idx, scp) => {
                    v.ClickedSubject
                        .TakeUntil(scp)
                        .Subscribe(_ => _selectedIndexEvent.Invoke(idx));
                });
                SetText(view, label);
                if (i == 0 && view.gameObject.activeSelf) {
                    DefaultFocus = view.GetComponentInChildren<Button>(true);
                }
            }
        }

        /// <summary>
        /// テキストの設定
        /// </summary>
        private void SetText(TextMeshProUGUI text, string content) {
            if (text == null) {
                return;
            }

            if (string.IsNullOrEmpty(content)) {
                text.enabled = false;
            }
            else {
                text.enabled = true;
                text.text = content;
            }
        }

        /// <summary>
        /// テキストの設定
        /// </summary>
        private void SetText(ButtonUIView buttonView, string content) {
            if (buttonView == null) {
                return;
            }

            if (string.IsNullOrEmpty(content)) {
                buttonView.gameObject.SetActive(false);
            }
            else {
                buttonView.gameObject.SetActive(true);
                buttonView.Text = content;
            }
        }
    }
}
