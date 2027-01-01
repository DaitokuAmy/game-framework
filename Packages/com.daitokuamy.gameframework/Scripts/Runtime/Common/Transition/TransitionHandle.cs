using System;
using System.Collections;
using Cysharp.Threading.Tasks;

namespace GameFramework {
    /// <summary>
    /// 遷移情報用インターフェース
    /// </summary>
    public interface ITransitionInfo<out TState>
        where TState : class {
        /// <summary>遷移向き</summary>
        TransitionDirection Direction { get; }
        /// <summary>遷移状態</summary>
        TransitionState State { get; }
        /// <summary>遷移失敗時の例外</summary>
        Exception Exception { get; }
        /// <summary>遷移前のState</summary>
        TState Prev { get; }
        /// <summary>遷移後のState</summary>
        TState Next { get; }

        /// <summary>終了通知</summary>
        event Action<TState> FinishedEvent;
    }

    /// <summary>
    /// 遷移確認用ハンドル
    /// </summary>
    public struct TransitionHandle<TState> : IEnumerator
        where TState : class {
        /// <summary>無効なハンドル</summary>
        public static readonly TransitionHandle<TState> Empty = new();

        private readonly ITransitionInfo<TState> _transitionInfo;

        /// <inheritdoc/>
        object IEnumerator.Current => null;

        /// <summary>結果</summary>
        public TState Result => Next;
        /// <summary>有効なハンドルか</summary>
        public bool IsValid => _transitionInfo != null;
        /// <summary>遷移完了か</summary>
        public bool IsDone => !IsValid || TransitionState == TransitionState.Completed ||
                              TransitionState == TransitionState.Canceled;
        /// <summary>例外</summary>
        public Exception Exception => _transitionInfo?.Exception ?? _exception;
        /// <summary>遷移前のState</summary>
        public TState Prev => _transitionInfo?.Prev;
        /// <summary>遷移後のState</summary>
        public TState Next => _transitionInfo?.Next;
        /// <summary>遷移向き</summary>
        public TransitionDirection Direction => _transitionInfo?.Direction ?? TransitionDirection.Forward;
        /// <summary>戻り遷移か</summary>
        public bool IsBack => Direction == TransitionDirection.Back;
        /// <summary>遷移状態</summary>
        public TransitionState TransitionState => _transitionInfo?.State ?? TransitionState.Invalid;

        private readonly Exception _exception;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public TransitionHandle(ITransitionInfo<TState> info) {
            _transitionInfo = info;
            _exception = null;
        }

        /// <summary>
        /// コンストラクタ(エラー用)
        /// </summary>
        public TransitionHandle(Exception exception) {
            _transitionInfo = null;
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
        
        /// <summary>完了を待機する</summary>
        public UniTask<TState> WaitAsync() {
            if (IsDone) {
                return Exception is { } exception ? UniTask.FromException<TState>(exception) : UniTask.FromResult(Result);
            }

            var completion = new UniTaskCompletionSource<TState>();
            var handle = this;
            var source = _transitionInfo;
            source.FinishedEvent += OnCompleted;
            return completion.Task;

            void OnCompleted(TState result) {
                source.FinishedEvent -= OnCompleted;
                if (handle.Exception is { } exception) {
                    completion.TrySetException(exception);
                }
                else {
                    completion.TrySetResult(result);
                }
            }
        }

        /// <summary>完了待機用の awaiter を取得する</summary>
        public UniTask<TState>.Awaiter GetAwaiter() {
            return WaitAsync().GetAwaiter();
        }
    }
}
