using System;

namespace GameFramework.UISystem {
    /// <summary>
    /// 要求パラメーターを受け取り、Dialog の結果を通知する Presenter
    /// </summary>
    public abstract class UIDialogPresenter<TScreen, TParameter, TResult> : UIScreenPresenter<TScreen, TParameter>
        where TScreen : UIScreen {
        internal Action<TResult> ResultReceiver { get; set; }

        /// <summary>
        /// 今回の表示要求を終了する結果を設定する
        /// </summary>
        protected void Complete(TResult result) => ResultReceiver?.Invoke(result);
    }
}
