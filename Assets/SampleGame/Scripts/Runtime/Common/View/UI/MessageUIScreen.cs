using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGameEngine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.View {
    /// <summary>
    /// 汎用メッセージダイアログ用のスクリーン
    /// </summary>
    public class MessageUIScreen : AnimatableUIScreen {
        [SerializeField, Tooltip("タイトル設定用テキスト")]
        private TextMeshProUGUI _titleText;
        [SerializeField, Tooltip("サブタイトル設定用テキスト")]
        private TextMeshProUGUI _subTitleText;
        [SerializeField, Tooltip("内容設定用テキスト")]
        private TextMeshProUGUI _contentText;
        [SerializeField, Tooltip("Decideボタン用のView")]
        private ButtonUIView _decideButtonView;
        [SerializeField, Tooltip("Cancelボタン用のView")]
        private ButtonUIView _cancelButtonView;

        private readonly ObservableEvent _clickedDecideEvent = new();
        private readonly ObservableEvent _clickedCancelEvent = new();

        /// <summary>決定ボタンの操作を通知</summary>
        public IReadOnlyObservableEvent ClickedDecideEvent => _clickedDecideEvent;
        /// <summary>キャンセルボタンの操作を通知</summary>
        public IReadOnlyObservableEvent ClickedCancelEvent => _clickedCancelEvent;

        /// <summary>
        /// 初期化処理
        /// </summary>
        /// <param name="title">タイトル</param>
        /// <param name="subTitle">サブタイトル</param>
        /// <param name="content">内容</param>
        /// <param name="decideText">決定ボタンの表示テキスト</param>
        /// <param name="cancelText">キャンセルボタンの表示テキスト</param>
        public void Setup(string title, string subTitle, string content, string decideText, string cancelText) {
            SetText(_titleText, title);
            SetText(_subTitleText, subTitle);
            SetText(_contentText, content);
            SetText(_decideButtonView, decideText);
            SetText(_cancelButtonView, cancelText);
            var focusView = _cancelButtonView.gameObject.activeSelf ? _cancelButtonView : _decideButtonView;
            DefaultFocus = focusView.GetComponentInChildren<Button>(true);
        }

        /// <summary>
        /// アクティブ時処理
        /// </summary>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);

            // ボタンの監視
            _decideButtonView.ClickedSubject
                .TakeUntil(scope)
                .Subscribe(_ => _clickedDecideEvent.Invoke());

            _cancelButtonView.ClickedSubject
                .TakeUntil(scope)
                .Subscribe(_ => _clickedCancelEvent.Invoke());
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
