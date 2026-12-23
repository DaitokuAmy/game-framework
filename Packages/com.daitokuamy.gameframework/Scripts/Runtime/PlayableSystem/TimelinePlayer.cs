using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace GameFramework.PlayableSystem {
    /// <summary>
    /// タイムライン再生するためのPlayer
    /// </summary>
    public sealed class TimelinePlayer {
        /// <summary>
        /// 再生制御用ハンドル
        /// </summary>
        public readonly struct Handle : IEnumerator {
            public static readonly Handle Empty = new();

            private readonly PlayingInfo _playingInfo;

            /// <inheritdoc/>
            object IEnumerator.Current => null;
            /// <summary>再生が完了しているか</summary>
            public bool IsDone => _playingInfo == null || _playingInfo.IsDone;

            /// <summary>
            /// コンストラクタ
            /// </summary>
            internal Handle(PlayingInfo info) {
                _playingInfo = info;
            }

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
                source.StopEvent += OnCompleted;
                return completion.Task;

                void OnCompleted() {
                    source.StopEvent -= OnCompleted;
                    completion.TrySetResult();
                }
            }

            /// <summary>完了待機用の awaiter を取得する</summary>
            public UniTask.Awaiter GetAwaiter() {
                return WaitAsync().GetAwaiter();
            }
        }

        /// <summary>
        /// 再生中情報
        /// </summary>
        internal class PlayingInfo {
            private readonly PlayableDirector _playableDirector;

            private bool _stopped;

            /// <summary>完了しているか</summary>
            public bool IsDone => _stopped;
            /// <summary>停止通知</summary>
            public event Action StopEvent;

            /// <summary>
            /// コンストラクタ
            /// </summary>
            public PlayingInfo(PlayableDirector playableDirector) {
                _playableDirector = playableDirector;
                _playableDirector.stopped += OnStopped;
            }

            /// <summary>
            /// 停止時処理
            /// </summary>
            private void OnStopped(PlayableDirector playableDirector) {
                _stopped = true;
                _playableDirector.stopped -= OnStopped;
                StopEvent?.Invoke();
                StopEvent = null;
            }
        }

        private readonly PlayableDirector _playableDirector;

        private PlayingInfo _playingInfo;
        private float _speed = 1.0f;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public TimelinePlayer(PlayableDirector playableDirector, DirectorUpdateMode updateMode) {
            _playableDirector = playableDirector;
            _playableDirector.playOnAwake = false;
            _playableDirector.timeUpdateMode = updateMode;
            _playableDirector.time = 0.0f;
            _playableDirector.Stop();
        }

        /// <summary>
        /// マニュアル更新処理
        /// </summary>
        public void ManualUpdate(float deltaTime) {
            if (_playableDirector.timeUpdateMode == DirectorUpdateMode.Manual) {
                if (_playableDirector.state == PlayState.Playing) {
                    _playableDirector.time += deltaTime * _speed;
                    _playableDirector.Evaluate();
                }
            }
        }

        /// <summary>
        /// 再生
        /// </summary>
        public Handle Play(TimelineAsset timelineAsset, bool loop = false) {
            if (timelineAsset == null) {
                return Handle.Empty;
            }

            _playableDirector.Stop();
            _playingInfo = new PlayingInfo(_playableDirector);
            _playableDirector.Play(timelineAsset, loop ? DirectorWrapMode.Loop : DirectorWrapMode.None);
            _playableDirector.Evaluate();
            SetSpeed(_speed);
            return new Handle(_playingInfo);
        }

        /// <summary>
        /// 停止
        /// </summary>
        public void Stop() {
            _playableDirector.Stop();
        }

        /// <summary>
        /// 再生速度の設定
        /// </summary>
        public void SetSpeed(float speed) {
            _speed = speed;

            if (!_playableDirector.playableGraph.IsValid()) {
                return;
            }

            _playableDirector.playableGraph.GetRootPlayable(0).SetSpeed(speed);
        }
    }
}
