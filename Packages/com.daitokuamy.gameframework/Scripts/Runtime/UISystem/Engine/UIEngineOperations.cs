using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// UI 操作を Engine の Tick で進め、実行スロットを解放してから結果を通知する
    /// </summary>
    internal sealed class UIEngineOperations : IDisposable {
        private static readonly object DefaultLane = new();

        private sealed class Operation {
            internal Coroutine Routine { get; }
            internal UniTaskCompletionSource Completion { get; } = new();
            internal Action<Exception> OnError { get; }
            internal object Lane { get; }

            internal Operation(IEnumerator routine, Action<Exception> onError, object lane) {
                Routine = new Coroutine(routine);
                OnError = onError;
                Lane = lane;
            }
        }

        private readonly Queue<Operation> _pending = new();
        private readonly List<Operation> _running = new();
        private readonly HashSet<object> _busyLanes = new();
        private bool _ticking;
        private bool _disposed;

        /// <summary>
        /// 次の Tick 以降に実行する操作を登録する
        /// </summary>
        internal UniTask Enqueue(Func<IEnumerator> routine, CancellationToken cancellationToken, Action<Exception> onError = null,
            object lane = null) {
            if (_disposed) {
                return UniTask.FromException(new ObjectDisposedException(nameof(UIEngineOperations)));
            }

            if (cancellationToken.IsCancellationRequested) {
                return UniTask.FromCanceled(cancellationToken);
            }

            var operation = new Operation(Run(), onError, lane ?? DefaultLane);
            _pending.Enqueue(operation);
            return operation.Completion.Task;

            IEnumerator Run() {
                cancellationToken.ThrowIfCancellationRequested();
                yield return routine();
            }
        }

        /// <summary>
        /// 現在の操作を一フレーム進める
        /// </summary>
        internal void Tick() {
            if (_ticking || _disposed) {
                return;
            }

            _ticking = true;
            try {
                var count = _pending.Count;
                for (var i = 0; i < count; i++) {
                    var operation = _pending.Dequeue();
                    if (_busyLanes.Add(operation.Lane)) {
                        _running.Add(operation);
                    }
                    else {
                        _pending.Enqueue(operation);
                    }
                }

                foreach (var operation in _running.ToArray()) {
                    if (_disposed) {
                        break;
                    }

                    Advance(operation);
                }
            }
            finally {
                _ticking = false;
            }
        }

        /// <summary>
        /// 操作を進め、終了したレーンを次の Tick に再利用できるようにする
        /// </summary>
        private void Advance(Operation operation) {
            Exception error = null;
            try {
                if (operation.Routine.MoveNext()) {
                    return;
                }
            }
            catch (Exception exception) {
                error = exception;
            }

            _running.Remove(operation);
            _busyLanes.Remove(operation.Lane);
            if (error == null) {
                operation.Completion.TrySetResult();
            }
            else {
                try {
                    operation.OnError?.Invoke(error);
                }
                catch (Exception cleanupError) {
                    error = new AggregateException(error, cleanupError);
                }

                operation.Completion.TrySetException(error);
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            _disposed = true;
            var cancellation = new OperationCanceledException();
            var running = _running.ToArray();
            _running.Clear();
            _busyLanes.Clear();
            foreach (var operation in running) {
                operation.Completion.TrySetException(cancellation);
            }

            while (_pending.TryDequeue(out var operation)) {
                operation.Completion.TrySetException(cancellation);
            }
        }

        /// <summary>
        /// ローダーの完了を確認し、PlayerLoop に継続処理を登録せず Tick へ戻す
        /// </summary>
        internal static IEnumerator WaitForLoad(UniTask<GameObject> operation) {
            while (operation.Status == UniTaskStatus.Pending) {
                yield return null;
            }
        }
    }
}
