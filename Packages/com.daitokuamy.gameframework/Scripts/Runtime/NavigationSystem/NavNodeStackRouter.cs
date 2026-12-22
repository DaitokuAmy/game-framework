using System;
using System.Collections.Generic;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// 実際に遷移したノードの履歴から経路を解決するRouter
    /// </summary>
    public sealed class NavNodeStackRouter : INavigationRouter, ITransactionalNavigationRouter, INavigationRouterContextReceiver {
        private readonly List<int> _history = new();

        private INavigationRouterContext _context;

        /// <inheritdoc/>
        public NavigationRouteResult Resolve(int currentNodeId, int destinationNodeId) {
            if (destinationNodeId == 0 || !MatchesCurrent(currentNodeId)) {
                return NavigationRouteResult.Failure();
            }

            var nextHistory = new List<int>(_history);
            var foundIndex = nextHistory.IndexOf(destinationNodeId);
            if (foundIndex >= 0) {
                nextHistory.RemoveRange(foundIndex, nextHistory.Count - foundIndex);
            }

            nextHistory.Add(destinationNodeId);
            return new NavigationRouteResult(destinationNodeId, NavigationDirection.Forward,
                new NavNodeStackRouteTransaction(nextHistory), _history.Count > 0 && destinationNodeId == _history[_history.Count - 1]);
        }

        /// <inheritdoc/>
        public NavigationRouteResult ResolveBack(int currentNodeId, int depth = 1) {
            if (depth <= 0 || _history.Count <= 1 || !MatchesCurrent(currentNodeId)) {
                return NavigationRouteResult.Failure();
            }

            var clampedDepth = depth < _history.Count ? depth : _history.Count - 1;
            var destinationIndex = _history.Count - 1 - clampedDepth;
            var nextHistory = _history.GetRange(0, destinationIndex + 1);
            return new NavigationRouteResult(nextHistory[destinationIndex], NavigationDirection.Back,
                new NavNodeStackRouteTransaction(nextHistory));
        }

        /// <inheritdoc/>
        void ITransactionalNavigationRouter.Commit(NavigationRouteResult route) {
            if (route.GetTransaction() is not NavNodeStackRouteTransaction transaction) {
                return;
            }

            _history.Clear();
            _history.AddRange(transaction.History);
        }

        /// <inheritdoc/>
        void ITransactionalNavigationRouter.Rollback(int currentNodeId) {
            if (currentNodeId == 0) {
                _history.Clear();
                return;
            }

            var foundIndex = _history.LastIndexOf(currentNodeId);
            if (foundIndex < 0) {
                _history.Clear();
                return;
            }

            _history.RemoveRange(foundIndex + 1, _history.Count - foundIndex - 1);
        }

        /// <inheritdoc/>
        void INavigationRouterContextReceiver.SetContext(INavigationRouterContext context) {
            if (_context != null) {
                throw new InvalidOperationException("Navigation router context is already set.");
            }

            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// 現在ノードだけを残して履歴をクリア
        /// </summary>
        public void ClearHistory() {
            ThrowIfHistoryCannotBeChanged();

            if (_history.Count <= 1) {
                return;
            }

            var currentNodeId = _history[_history.Count - 1];
            _history.Clear();
            _history.Add(currentNodeId);
        }

        /// <summary>
        /// 現在ノードを維持したまま履歴を置換
        /// </summary>
        /// <param name="history">現在ノードを末尾に含む履歴</param>
        public void SetHistory(IReadOnlyList<int> history) {
            ThrowIfHistoryCannotBeChanged();

            if (history == null) {
                throw new ArgumentNullException(nameof(history));
            }

            if (_history.Count == 0) {
                throw new InvalidOperationException("Navigation history is not initialized.");
            }

            if (history.Count == 0) {
                throw new ArgumentException("Navigation history must contain the current node.", nameof(history));
            }

            var currentNodeId = _history[^1];
            if (history[^1] != currentNodeId) {
                throw new ArgumentException("Navigation history must end with the current node.", nameof(history));
            }

            var nodeIds = new HashSet<int>();
            for (var i = 0; i < history.Count; i++) {
                var nodeId = history[i];
                if (!_context.ContainsNode(nodeId)) {
                    throw new ArgumentException($"Navigation node was not found. Node ID: {nodeId}", nameof(history));
                }

                if (!nodeIds.Add(nodeId)) {
                    throw new ArgumentException("Navigation history contains a duplicated node ID.", nameof(history));
                }
            }

            _history.Clear();
            for (var i = 0; i < history.Count; i++) {
                _history.Add(history[i]);
            }
        }

        /// <summary>
        /// NavigationSystemの現在位置と履歴末尾が一致するか確認
        /// </summary>
        /// <param name="currentNodeId">NavigationSystemの現在ノードID</param>
        /// <returns>現在位置が一致するか</returns>
        private bool MatchesCurrent(int currentNodeId) {
            return _history.Count == 0 ? currentNodeId == 0 : _history[_history.Count - 1] == currentNodeId;
        }

        /// <summary>
        /// 履歴を変更できない状態の場合に例外を送出
        /// </summary>
        private void ThrowIfHistoryCannotBeChanged() {
            if (_context == null) {
                throw new InvalidOperationException("Navigation router context is not set.");
            }

            if (_context.IsDisposed) {
                throw new ObjectDisposedException(nameof(NavigationEngine));
            }

            if (_context.IsTransitioning) {
                throw new InvalidOperationException("Navigation history cannot be changed while transitioning.");
            }

            if (_history.Count > 0 && _history[_history.Count - 1] != _context.CurrentNodeId) {
                throw new InvalidOperationException("Navigation history does not match the current node.");
            }
        }
    }
}
