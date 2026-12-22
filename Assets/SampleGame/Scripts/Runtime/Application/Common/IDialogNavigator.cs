using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace SampleGame.Application {
    /// <summary>
    /// 所属するスコープで共通の Dialog を表示する
    /// </summary>
    public interface IDialogNavigator {
        /// <summary>
        /// メッセージを表示し、決定されたかを返す
        /// </summary>
        /// <param name="title">タイトル</param>
        /// <param name="message">本文</param>
        /// <param name="subTitle">補足タイトル</param>
        /// <param name="decideText">決定ボタンの文言</param>
        /// <param name="cancelText">キャンセルボタンの文言</param>
        /// <param name="useBackgroundCancel">背面タップでキャンセルするか</param>
        /// <param name="cancellationToken">表示要求を中止するトークン</param>
        UniTask<bool> ShowMessageDialogAsync(string title, string message, string subTitle = "", string decideText = "決定",
            string cancelText = "キャンセル", bool useBackgroundCancel = false, CancellationToken cancellationToken = default);

        /// <summary>
        /// 選択肢を表示し、選択した項目のインデックスを返す
        /// </summary>
        /// <param name="title">タイトル</param>
        /// <param name="itemLabels">選択肢の文言</param>
        /// <param name="closeText">閉じるボタンの文言</param>
        /// <param name="useBackgroundCancel">背面タップでキャンセルするか</param>
        /// <param name="cancellationToken">表示要求を中止するトークン</param>
        UniTask<int> ShowSelectionDialogAsync(string title, IReadOnlyList<string> itemLabels, string closeText = "閉じる",
            bool useBackgroundCancel = false, CancellationToken cancellationToken = default);
    }
}
