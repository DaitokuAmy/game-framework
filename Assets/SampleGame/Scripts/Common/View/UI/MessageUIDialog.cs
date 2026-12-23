using GameFramework.UISystem;
using GameFramework;
using R3;
using SampleGameEngine;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SampleGame.View {
    /// <summary>
    /// 汎用メッセージダイアログ用のスクリーン
    /// </summary>
    public class MessageUIDialog : AnimatableUIDialog {
        /// <summary>
        /// 結果のIndex
        /// </summary>
        public enum Result {
            Invalid = -1,
            Cancel = 0,
            Decide = 1,
        }
        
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

        /// <inheritdoc/>
        protected override int CanceledIndex => (int)Result.Cancel;

        /// <summary>
        /// 初期化処理
        /// </summary>
        /// <param name="title">タイトル</param>
        /// <param name="subTitle">サブタイトル</param>
        /// <param name="content">内容</param>
        /// <param name="decideText">決定ボタンの表示テキスト</param>
        /// <param name="cancelText">キャンセルボタンの表示テキスト</param>
        /// <param name="useBackgroundCancel">背面キャンセルボタンを使うか</param>
        public void Setup(string title, string subTitle, string content, string decideText, string cancelText, bool useBackgroundCancel = true) {
            SetText(_titleText, title);
            SetText(_subTitleText, subTitle);
            SetText(_contentText, content);
            SetText(_decideButtonView, decideText);
            SetText(_cancelButtonView, cancelText);
            UseBackgroundButton = useBackgroundCancel;
        }

        /// <summary>
        /// アクティブ時処理
        /// </summary>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);

            // ボタンの監視
            _decideButtonView.ClickedSubject
                .TakeUntil(scope)
                .Subscribe(_ => SelectIndex((int)Result.Decide));

            _cancelButtonView.ClickedSubject
                .TakeUntil(scope)
                .Subscribe(_ => SelectIndex((int)Result.Cancel));

            FocusDefaultButton(scope);
        }

        /// <summary>
        /// 確認ダイアログにフォーカスを移し、閉じると元の項目へ戻す
        /// </summary>
        /// <param name="scope">ダイアログがアクティブな期間のスコープ</param>
        private void FocusDefaultButton(IScope scope) {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) {
                return;
            }

            var view = _cancelButtonView.gameObject.activeInHierarchy ? _cancelButtonView : _decideButtonView;
            var button = view.GetComponentInChildren<Button>();
            if (button == null) {
                return;
            }

            var previous = eventSystem.currentSelectedGameObject;
            button.Select();
            scope.ExpiredEvent += () => {
                if (eventSystem != null && previous != null && previous.activeInHierarchy) {
                    eventSystem.SetSelectedGameObject(previous);
                }
            };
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
