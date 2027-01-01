using System;
using System.Collections.Generic;

namespace GameFramework.UISystem {
    /// <summary>
    /// 独立した解放処理を最後まで実行し、失敗をまとめて報告する
    /// </summary>
    internal sealed class UIEngineCleanup {
        private List<Exception> _errors;

        /// <summary>
        /// Presenter やローダーなどの解放処理を実行する
        /// </summary>
        internal void Run(Action release) {
            try {
                release();
            }
            catch (Exception exception) {
                (_errors ??= new List<Exception>()).Add(exception);
            }
        }

        /// <summary>
        /// 全解放処理の終了後に失敗を通知する
        /// </summary>
        internal void ThrowIfFailed() {
            if (_errors != null) {
                throw new AggregateException("UI cleanup failed.", _errors).Flatten();
            }
        }
    }
}
