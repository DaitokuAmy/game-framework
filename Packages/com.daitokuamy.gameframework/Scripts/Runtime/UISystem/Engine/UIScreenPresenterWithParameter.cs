namespace GameFramework.UISystem {
    /// <summary>
    /// 表示要求ごとにパラメーターを受け取る Presenter
    /// </summary>
    public abstract class UIScreenPresenter<TScreen, TParameter> : UIScreenPresenter<TScreen> where TScreen : UIScreen {
        /// <summary>今回の表示パラメーター</summary>
        protected TParameter Parameter { get; private set; }

        /// <summary>
        /// 表示開始前にパラメーターを受け取る
        /// </summary>
        protected virtual void SetParameter(TParameter parameter) { }

        /// <summary>
        /// Engine の表示処理内でパラメーターを設定する
        /// </summary>
        internal void Configure(TParameter parameter) {
            Parameter = parameter;
            SetParameter(parameter);
        }
    }
}
