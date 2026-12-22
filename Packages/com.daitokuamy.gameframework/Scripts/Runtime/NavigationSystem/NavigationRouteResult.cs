namespace GameFramework.NavigationSystem {
    /// <summary>
    /// 経路解決の結果
    /// </summary>
    public readonly struct NavigationRouteResult {
        private readonly object _transaction;
        private readonly bool _isNoOp;

        /// <summary>解決に成功したか</summary>
        public bool IsSuccess { get; }

        /// <summary>遷移先ノードID</summary>
        public int DestinationNodeId { get; }

        /// <summary>遷移方向</summary>
        public NavigationDirection Direction { get; }

        /// <summary>現在のRouter経路と同一か</summary>
        internal bool IsNoOp => _isNoOp;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="isSuccess">解決に成功したか</param>
        /// <param name="destinationNodeId">遷移先のノードID</param>
        /// <param name="direction">遷移方向</param>
        private NavigationRouteResult(bool isSuccess, int destinationNodeId, NavigationDirection direction, object transaction, bool isNoOp) {
            IsSuccess = isSuccess;
            DestinationNodeId = destinationNodeId;
            Direction = direction;
            _transaction = transaction;
            _isNoOp = isNoOp;
        }

        /// <summary>
        /// Router内部の確定情報を持つ成功結果のコンストラクタ
        /// </summary>
        /// <param name="destinationNodeId">遷移先のノードID</param>
        /// <param name="direction">遷移方向</param>
        /// <param name="transaction">Router内部の確定情報</param>
        internal NavigationRouteResult(int destinationNodeId, NavigationDirection direction, object transaction, bool isNoOp = false)
            : this(true, destinationNodeId, direction, transaction, isNoOp) {
        }

        /// <summary>
        /// 成功結果の生成
        /// </summary>
        /// <param name="destinationNodeId">遷移先のノードID</param>
        /// <param name="direction">遷移方向</param>
        /// <returns>成功を表す経路解決結果</returns>
        public static NavigationRouteResult Success(int destinationNodeId, NavigationDirection direction) => new(true, destinationNodeId, direction, null, false);

        /// <summary>
        /// 失敗結果の生成
        /// </summary>
        /// <returns>失敗を表す経路解決結果</returns>
        public static NavigationRouteResult Failure() => new(false, 0, NavigationDirection.Forward, null, false);

        /// <summary>
        /// Router内部の確定情報を取得
        /// </summary>
        /// <returns>Router内部の確定情報</returns>
        internal object GetTransaction() => _transaction;

    }
}
