using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// 先読みの完了を監視し、その保持を解除するハンドル
    /// </summary>
    public sealed class NavNodeWarmUpHandle : IDisposable {
        private UniTaskCompletionSource _completion;
        private Action<NavNodeWarmUpHandle> _release;
        private Exception _exception;
        private bool _completed;

        /// <summary>先読み対象のID</summary>
        public int NodeId { get; }

        /// <summary>要求された先読み段階</summary>
        public NavNodeWarmUpLevel Level { get; }

        /// <summary>先読み処理が終端したか</summary>
        public bool IsDone => _completed || _exception != null;

        /// <summary>失敗またはキャンセル理由</summary>
        public Exception Exception => _exception;

        /// <summary>先読み処理の完了または保持の失効を待機するタスク</summary>
        public UniTask Completion {
            get {
                if (_exception != null) {
                    return UniTask.FromException(_exception);
                }

                if (_completed) {
                    return UniTask.CompletedTask;
                }

                _completion ??= new UniTaskCompletionSource();
                return _completion.Task;
            }
        }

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
        public UniTask.Awaiter GetAwaiter() => Completion.GetAwaiter();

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
            _completed = true;
            _completion?.TrySetResult();
        }

        /// <summary>
        /// 先読みの失敗または保持の失効を通知する
        /// </summary>
        internal void Fail(Exception exception) {
            _release = null;
            _exception ??= exception;
            _completion?.TrySetException(_exception);
        }
    }
}
