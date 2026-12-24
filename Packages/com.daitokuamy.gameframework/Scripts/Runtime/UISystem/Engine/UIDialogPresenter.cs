using System;

namespace GameFramework.UISystem {
    /// <summary>
    /// エンジンが決定したダイアログの描画順を受け取る
    /// </summary>
    internal interface IUIDialogSortingOrderReceiver {
        /// <summary>
        /// ダイアログの描画順を設定
        /// </summary>
        /// <param name="sortingOrder">現在の描画順</param>
        void SetSortingOrder(int sortingOrder);
    }

    /// <summary>
    /// 要求パラメーターを受け取り、Dialog の結果を通知する Presenter
    /// </summary>
    public abstract class UIDialogPresenter<TScreen, TParameters, TResult> : UIScreenPresenter<TScreen, TParameters>, IUIDialogSortingOrderReceiver
        where TScreen : UIScreen {
        /// <summary>現在のダイアログの描画順</summary>
        protected int SortingOrder { get; private set; }
        /// <summary>現在の表示要求へ結果を通知するコールバック</summary>
        internal Action<TResult> ResultReceiver { get; set; }

        /// <inheritdoc/>
        void IUIDialogSortingOrderReceiver.SetSortingOrder(int sortingOrder) => SortingOrder = sortingOrder;

        /// <summary>
        /// 今回の表示要求を終了する結果を設定する
        /// </summary>
        /// <param name="result">表示要求の呼び出し元に返す結果</param>
        protected void Complete(TResult result) => ResultReceiver?.Invoke(result);
    }
}
