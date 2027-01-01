using System.Collections.Generic;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// Stack Routerの確定候補
    /// </summary>
    internal sealed class NavNodeStackRouteTransaction {
        /// <summary>確定後の履歴</summary>
        public IReadOnlyList<int> History { get; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="history">確定後の履歴</param>
        public NavNodeStackRouteTransaction(IReadOnlyList<int> history) {
            History = history;
        }
    }
}
