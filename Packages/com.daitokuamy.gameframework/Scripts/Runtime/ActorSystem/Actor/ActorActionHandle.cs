using System.Collections;
using Cysharp.Threading.Tasks;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// ActorActionの非同期ハンドリング用
    /// </summary>
    public readonly struct ActorActionHandle : IEnumerator {
        /// <summary>無効なハンドル</summary>
        public static readonly ActorActionHandle Empty = new();

        private readonly ActorActionPlayer.PlayingInfo _playingInfo;

        /// <summary>完了しているか</summary>
        public bool IsDone => _playingInfo == null || _playingInfo.IsDone;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        internal ActorActionHandle(ActorActionPlayer.PlayingInfo playingInfo) {
            _playingInfo = playingInfo;
        }

        /// <inheritdoc/>
        object IEnumerator.Current => null;

        /// <inheritdoc/>
        bool IEnumerator.MoveNext() {
            return !IsDone;
        }

        /// <inheritdoc/>
        void IEnumerator.Reset() {
        }
        
        /// <summary>完了を待機する</summary>
        public UniTask WaitAsync() {
            if (IsDone) {
                return UniTask.CompletedTask;
            }

            var completion = new UniTaskCompletionSource();
            var source = _playingInfo;
            source.FinishedEvent += OnCompleted;
            return completion.Task;

            void OnCompleted() {
                source.FinishedEvent -= OnCompleted;
                completion.TrySetResult();
            }
        }

        /// <summary>完了待機用の awaiter を取得する</summary>
        public UniTask.Awaiter GetAwaiter() {
            return WaitAsync().GetAwaiter();
        }
        
        /// <summary>
        /// アクションの遷移
        /// </summary>
        public bool Next(object[] args) {
            if (_playingInfo == null) {
                return false;
            }
            
            return _playingInfo.Next(args);
        } 

        /// <summary>
        /// 停止
        /// </summary>
        public void Stop() {
            if (_playingInfo == null) {
                return;
            }
            
            _playingInfo.Cancel();
        }
    }
}
