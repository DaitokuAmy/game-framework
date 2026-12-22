using System;
using System.Threading;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// 先読みの完了を監視し、その保持を解除するハンドル
    /// </summary>
    public sealed class NavNodeWarmUpHandle : IDisposable {
        private readonly AsyncOperator _operation = new();
        private Action<NavNodeWarmUpHandle> _release;
        private AsyncOperationHandle? _invalidated;

        /// <summary>先読み対象のID</summary>
        public int NodeId { get; }

        /// <summary>要求された先読み段階</summary>
        public NavNodeWarmUpLevel Level { get; }

        /// <summary>先読み処理が終端したか</summary>
        public bool IsDone => _operation.IsDone;

        /// <summary>失敗またはキャンセル理由</summary>
        public Exception Exception => _operation.Exception ?? _invalidated?.Exception;

        /// <summary>先読み処理の完了ハンドル</summary>
        public AsyncOperationHandle Completion => _invalidated ?? _operation.GetHandle();

        internal CancellationToken Cancellation { get; }
        internal bool IsReleased => _release == null;

        /// <summary>
        /// 先読み要求と保持を解放する処理を設定する
        /// </summary>
        internal NavNodeWarmUpHandle(int nodeId, NavNodeWarmUpLevel level, CancellationToken cancellation, Action<NavNodeWarmUpHandle> release) {
            NodeId = nodeId;
            Level = level;
            Cancellation = cancellation;
            _release = release;
        }

        /// <summary>
        /// 先読みの完了を待機する
        /// </summary>
        public AsyncOperationHandleAwaiter GetAwaiter() => new(Completion);

        /// <inheritdoc/>
        public void Dispose() {
            var release = _release;
            _release = null;
            release?.Invoke(this);
        }

        /// <summary>
        /// 先読みの完了を通知する
        /// </summary>
        internal void Complete() {
            if (!_operation.IsDone) {
                _operation.Completed();
            }
        }

        /// <summary>
        /// 先読みの失敗または保持の失効を通知する
        /// </summary>
        internal void Fail(Exception exception) {
            _release = null;
            if (!_operation.IsDone) {
                _operation.Aborted(exception);
            }
            else if (_operation.IsCompleted) {
                _invalidated = AsyncOperator.CreateAbortedOperator(exception).GetHandle();
            }
        }
    }
}
