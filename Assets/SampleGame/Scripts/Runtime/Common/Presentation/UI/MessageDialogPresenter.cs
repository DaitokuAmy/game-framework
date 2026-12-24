using System.Collections;
using GameFramework.UISystem;
using GameFramework;
using SampleGame.View;
using VContainer;

namespace SampleGame.Presentation {
    /// <summary>
    /// メッセージ Dialog の表示と選択結果を管理する
    /// </summary>
    public sealed class MessageDialogPresenter : UIDialogPresenter<MessageUIScreen, MessageDialogPresenter.Parameters, MessageDialogPresenter.Result> {
        /// <summary>Dialog Prefab のアセット ID</summary>
        public const string AssetId = "Assets/SampleGame/UI/Resident/Prefabs/Screen/pfb_ui_resident_message_screen.prefab";

        /// <summary>
        /// メッセージ画面の表示結果
        /// </summary>
        public enum Result {
            /// <summary>キャンセル</summary>
            Cancelled,
            /// <summary>決定</summary>
            Decided,
        }

        /// <summary>
        /// メッセージ画面に表示する内容
        /// </summary>
        public readonly struct Parameters {
            /// <summary>タイトル</summary>
            public string Title { get; }
            /// <summary>補足タイトル</summary>
            public string SubTitle { get; }
            /// <summary>メッセージ本文</summary>
            public string Message { get; }
            /// <summary>決定ボタンの文言</summary>
            public string DecideText { get; }
            /// <summary>キャンセルボタンの文言</summary>
            public string CancelText { get; }

            /// <summary>
            /// メッセージ画面の表示内容を設定
            /// </summary>
            /// <param name="title">タイトル</param>
            /// <param name="subTitle">補足タイトル</param>
            /// <param name="message">メッセージ本文</param>
            /// <param name="decideText">決定ボタンの文言</param>
            /// <param name="cancelText">キャンセルボタンの文言</param>
            public Parameters(string title, string subTitle, string message, string decideText, string cancelText) {
                Title = title;
                SubTitle = subTitle;
                Message = message;
                DecideText = decideText;
                CancelText = cancelText;
            }
        }

        [Inject]
        private IBackdropService _backdrop;

        /// <inheritdoc/>
        public override string ScreenAssetId => AssetId;

        /// <inheritdoc/>
        protected override IEnumerator InitializeRoutine(IScope scope) {
            var view = View;
            view.Setup(Parameter.Title, Parameter.SubTitle, Parameter.Message, Parameter.DecideText, Parameter.CancelText);
            view.ClickedDecideEvent.Subscribe(OnClickedDecide).RegisterTo(scope);
            view.ClickedCancelEvent.Subscribe(OnClickedCancel).RegisterTo(scope);
            yield break;
        }

        /// <inheritdoc/>
        protected override void PreShow(IScope scope) {
            _backdrop.ShowBehind(() => SortingOrder).RegisterTo(scope);
        }

        /// <summary>
        /// 決定操作を表示結果として通知
        /// </summary>
        private void OnClickedDecide() => Complete(Result.Decided);

        /// <summary>
        /// キャンセル操作を表示結果として通知
        /// </summary>
        private void OnClickedCancel() => Complete(Result.Cancelled);
    }
}
