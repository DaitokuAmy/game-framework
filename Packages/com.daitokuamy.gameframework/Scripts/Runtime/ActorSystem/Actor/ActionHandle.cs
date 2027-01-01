using System.Collections;
using Cysharp.Threading.Tasks;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// 一回分のアクション表示の終了を観測するハンドル
    /// </summary>
    public sealed class ActionHandle : IEnumerator {
        private readonly UniTaskCompletionSource<ActionPlaybackResult> _completion = new();

        /// <summary>表示中か</summary>
        public bool IsPlaying => !Result.HasValue;
        /// <summary>終了理由。表示中はnull</summary>
        public ActionPlaybackResult? Result { get; private set; }
        /// <inheritdoc/>
        object IEnumerator.Current => null;

        /// <summary>
        /// Playerが新しい再生のハンドルを生成する
        /// </summary>
        internal ActionHandle() {
        }

        /// <summary>
        /// 表示の終了を待つawaiterを取得する
        /// </summary>
        public UniTask<ActionPlaybackResult>.Awaiter GetAwaiter() {
            return _completion.Task.GetAwaiter();
        }

        /// <inheritdoc/>
        bool IEnumerator.MoveNext() {
            return IsPlaying;
        }

        /// <inheritdoc/>
        void IEnumerator.Reset() {
        }

        /// <summary>
        /// 終了理由を確定して待機者へ通知する
        /// </summary>
        /// <param name="result">再生の終了理由</param>
        internal void Complete(ActionPlaybackResult result) {
            Result = result;
            _completion.TrySetResult(result);
        }
    }
}
