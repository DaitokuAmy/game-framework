using System;
using System.Collections;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Runtime.CompilerServices;

namespace GameFramework {
    /// <summary>
    /// 非同期処理汎用オペレーター
    /// </summary>
    /// 
    /// <example>
    /// public class OperatorClass {
    ///     public AsyncOperationHandle HogeAsync() {
    ///         var op = new AsyncOperator();
    ///         // 非同期処理
    ///         InternalAsync(() => {
    ///             // 非同期完了
    ///             op.Completed();
    ///         }
    ///         return op;
    ///     }
    /// }
    ///
    /// public class SampleClass {
    ///     public IEnumerator SetupRoutine() {
    ///         var operatorClass = new OperatorClass();
    ///         var handle = operatorClass.HogeAsync();
    ///         yield return handle;
    ///     }
    /// }
    /// </example>
    public class AsyncOperator {
        /// <summary>正常終了か</summary>
        public bool IsCompleted { get; private set; }
        /// <summary>エラー内容</summary>
        public Exception Exception { get; private set; }
        /// <summary>エラー終了か</summary>
        public bool IsError => Exception != null;
        /// <summary>完了しているか</summary>
        public bool IsDone => IsCompleted || IsError;

        /// <summary>完了通知イベント</summary>
        public event Action CompletedEvent;
        /// <summary>キャンセル通知イベント</summary>
        public event Action<Exception> AbortedEvent;

        /// <summary>
        /// 完了済みOperatorの生成
        /// </summary>
        public static AsyncOperator CreateCompletedOperator() {
            var op = new AsyncOperator();
            op.Completed();
            return op;
        }

        /// <summary>
        /// エラー済みOperatorの生成
        /// </summary>
        public static AsyncOperator CreateAbortedOperator(Exception exception) {
            var op = new AsyncOperator();
            op.Aborted(exception);
            return op;
        }

        /// <summary>
        /// ハンドルへの暗黙型変換
        /// </summary>
        public static implicit operator AsyncOperationHandle(AsyncOperator source) {
            return source.GetHandle();
        }

        /// <summary>
        /// ハンドルの取得
        /// </summary>
        public AsyncOperationHandle GetHandle() {
            return new AsyncOperationHandle(this);
        }

        /// <summary>
        /// 完了時に呼び出す処理
        /// </summary>
        public void Completed() {
            if (IsDone) {
                throw new InvalidOperationException("Duplicate completion action.");
            }

            IsCompleted = true;
            CompletedEvent?.Invoke();
            CompletedEvent = null;
            AbortedEvent = null;
        }

        /// <summary>
        /// エラー時に呼び出す処理
        /// </summary>
        /// <param name="exception">エラー原因</param>
        public void Aborted(Exception exception = null) {
            if (IsDone) {
                throw new InvalidOperationException("Duplicate abort action.");
            }

            if (exception == null) {
                exception = new OperationCanceledException("Canceled operation");
            }

            Exception = exception;
            AbortedEvent?.Invoke(exception);
            CompletedEvent = null;
            AbortedEvent = null;
        }
    }

    /// <summary>
    /// 非同期処理ハンドル用オペレーター
    /// </summary>
    public class AsyncOperator<T> {
        /// <summary>結果</summary>
        public T Result { get; private set; }
        /// <summary>正常終了か</summary>
        public bool IsCompleted { get; private set; }
        /// <summary>エラー内容</summary>
        public Exception Exception { get; private set; }
        /// <summary>エラー終了か</summary>
        public bool IsError => Exception != null;
        /// <summary>完了しているか</summary>
        public bool IsDone => IsCompleted || IsError;

        /// <summary>完了通知イベント</summary>
        public event Action<T> CompletedEvent;
        /// <summary>エラー通知イベント</summary>
        public event Action<Exception> AbortedEvent;

        /// <summary>
        /// ハンドルへの暗黙型変換
        /// </summary>
        public static implicit operator AsyncOperationHandle<T>(AsyncOperator<T> source) {
            return source.GetHandle();
        }

        /// <summary>
        /// 完了済みOperatorの生成
        /// </summary>
        public static AsyncOperator<T> CreateCompletedOperator(T result) {
            var op = new AsyncOperator<T>();
            op.Completed(result);
            return op;
        }

        /// <summary>
        /// エラー済みOperatorの生成
        /// </summary>
        public static AsyncOperator<T> CreateAbortedOperator(Exception exception) {
            var op = new AsyncOperator<T>();
            op.Aborted(exception);
            return op;
        }

        /// <summary>
        /// ハンドルの取得
        /// </summary>
        public AsyncOperationHandle<T> GetHandle() {
            return new AsyncOperationHandle<T>(this);
        }

        /// <summary>
        /// 完了時に呼び出す処理
        /// </summary>
        public void Completed(T result) {
            if (IsDone) {
                throw new InvalidOperationException("Duplicate completion action.");
            }

            Result = result;
            IsCompleted = true;
            CompletedEvent?.Invoke(result);
            CompletedEvent = null;
            AbortedEvent = null;
        }

        /// <summary>
        /// エラー時に呼び出す処理
        /// </summary>
        /// <param name="exception">エラー原因</param>
        public void Aborted(Exception exception = null) {
            if (IsDone) {
                throw new InvalidOperationException("Duplicate abort action.");
            }

            if (exception == null) {
                exception = new OperationCanceledException("Canceled operation");
            }

            Exception = exception;
            AbortedEvent?.Invoke(exception);
            CompletedEvent = null;
            AbortedEvent = null;
        }
    }

    /// <summary>
    /// 一連の処理を表すインターフェース
    /// </summary>
    public readonly struct AsyncOperationHandle : IEnumerator {
        /// <summary>キャンセル済みHandle</summary>
        public static readonly AsyncOperationHandle CanceledHandle = new(new OperationCanceledException());
        /// <summary>完了済みHandle</summary>
        public static readonly AsyncOperationHandle CompletedHandle = new();

        private readonly AsyncOperator _asyncOperator;
        private readonly Exception _exception;

        /// <summary>完了しているか</summary>
        public bool IsDone => _asyncOperator == null || _asyncOperator.IsDone || IsError;
        /// <summary>エラー終了か</summary>
        public bool IsError => Exception != null;
        /// <summary>キャンセル時のエラー</summary>
        public Exception Exception => _asyncOperator?.Exception ?? _exception;

        /// <inheritdoc/>
        object IEnumerator.Current => null;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="asyncOperator">非同期通知用インスタンス</param>
        internal AsyncOperationHandle(AsyncOperator asyncOperator) {
            _asyncOperator = asyncOperator;
            _exception = null;
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="exception">例外</param>
        internal AsyncOperationHandle(Exception exception) {
            _asyncOperator = null;
            _exception = exception;
        }

        /// <inheritdoc/>
        bool IEnumerator.MoveNext() {
            return !IsDone;
        }

        /// <inheritdoc/>
        void IEnumerator.Reset() {
            throw new NotImplementedException();
        }

        /// <summary>
        /// 通知の購読
        /// </summary>
        /// <param name="onCompleted">完了時通知</param>
        /// <param name="onError">エラー時通知</param>
        public void ListenTo(Action onCompleted, Action<Exception> onError = null) {
            if (_asyncOperator == null || _asyncOperator.IsDone) {
                var exception = Exception;
                if (exception != null) {
                    onError?.Invoke(exception);
                }
                else {
                    onCompleted?.Invoke();
                }
                
                return;
            }

            if (onCompleted != null) {
                _asyncOperator.CompletedEvent += onCompleted;
            }

            if (onError != null) {
                _asyncOperator.AbortedEvent += onError;
            }
        }
    }

    /// <summary>
    /// 一連の処理を表すインターフェース
    /// </summary>
    public readonly struct AsyncOperationHandle<T> : IEnumerator {
        /// <summary>キャンセル済みHandle</summary>
        public static readonly AsyncOperationHandle<T> CanceledHandle = new(new OperationCanceledException());
        /// <summary>完了済みHandle</summary>
        public static readonly AsyncOperationHandle<T> CompletedHandle = new();

        private readonly AsyncOperator<T> _asyncOperator;
        private readonly Exception _exception;

        /// <summary>結果</summary>
        public T Result => _asyncOperator != null ? _asyncOperator.Result : default;
        /// <summary>完了しているか</summary>
        public bool IsDone => _asyncOperator == null || _asyncOperator.IsDone || IsError;
        /// <summary>エラー終了か</summary>
        public bool IsError => Exception != null;
        /// <summary>キャンセル時のエラー</summary>
        public Exception Exception => _asyncOperator?.Exception ?? _exception;

        /// <inheritdoc/>
        object IEnumerator.Current => null;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="asyncOperator">非同期通知用インスタンス</param>
        internal AsyncOperationHandle(AsyncOperator<T> asyncOperator) {
            _asyncOperator = asyncOperator;
            _exception = null;
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="exception">例外</param>
        internal AsyncOperationHandle(Exception exception) {
            _asyncOperator = null;
            _exception = exception;
        }

        /// <inheritdoc/>
        bool IEnumerator.MoveNext() {
            return !IsDone;
        }

        /// <inheritdoc/>
        void IEnumerator.Reset() {
            throw new NotImplementedException();
        }

        /// <summary>
        /// 通知の購読
        /// </summary>
        /// <param name="onCompleted">完了時通知</param>
        /// <param name="onError">エラー時通知</param>
        public void ListenTo(Action<T> onCompleted, Action<Exception> onError = null) {
            if (_asyncOperator == null || _asyncOperator.IsDone) {
                var exception = Exception;
                if (exception != null) {
                    onError?.Invoke(exception);
                }
                else {
                    onCompleted?.Invoke(Result);
                }

                return;
            }

            if (onCompleted != null) {
                _asyncOperator.CompletedEvent += onCompleted;
            }

            if (onError != null) {
                _asyncOperator.AbortedEvent += onError;
            }
        }
    }

    /// <summary>
    /// AsyncOperationHandle用のAwaiter
    /// </summary>
    public readonly struct AsyncOperationHandleAwaiter : INotifyCompletion {
        private readonly AsyncOperationHandle _handle;

        /// <summary>完了しているか</summary>
        public bool IsCompleted {
            [DebuggerHidden]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _handle.IsDone;
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        [DebuggerHidden]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AsyncOperationHandleAwaiter(AsyncOperationHandle handle) {
            _handle = handle;
        }
        
        /// <summary>
        /// Await開始時の処理
        /// </summary>
        [DebuggerHidden]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted(Action continuation) {
            _handle.ListenTo(continuation);
        }

        /// <summary>
        /// 結果の取得
        /// </summary>
        [DebuggerHidden]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void GetResult() {
            if (_handle.Exception != null) {
                ExceptionDispatchInfo.Capture(_handle.Exception).Throw();
            }
        }
    }

    /// <summary>
    /// AsyncOperationHandle用のAwaiter
    /// </summary>
    public readonly struct AsyncOperationHandleAwaiter<T> : INotifyCompletion {
        private readonly AsyncOperationHandle<T> _handle;

        /// <summary>完了しているか</summary>
        public bool IsCompleted {
            [DebuggerHidden]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _handle.IsDone;
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        [DebuggerHidden]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AsyncOperationHandleAwaiter(AsyncOperationHandle<T> handle) {
            _handle = handle;
        }
        
        /// <summary>
        /// Await開始時の処理
        /// </summary>
        [DebuggerHidden]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted(Action continuation) {
            _handle.ListenTo(_ => continuation());
        }

        /// <summary>
        /// 結果の取得
        /// </summary>
        [DebuggerHidden]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T GetResult() {
            if (_handle.Exception != null) {
                ExceptionDispatchInfo.Capture(_handle.Exception).Throw();
            }

            return _handle.Result;
        }
    }
}
