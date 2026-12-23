using System;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// Tweenのloop再生方式
    /// </summary>
    public enum LoopType {
        /// <summary>各サイクルを始点から再生</summary>
        Restart = 0,
        /// <summary>サイクルごとに再生方向を反転</summary>
        Yoyo = 1,
    }

    /// <summary>
    /// Tweenの基底クラス（Tweener/Sequence共通）
    /// </summary>
    public abstract class Tween {
        /// <summary>
        /// Tweenの状態
        /// </summary>
        private enum TweenState {
            /// <summary>未開始</summary>
            Idle,

            /// <summary>再生中</summary>
            Playing,

            /// <summary>一時停止</summary>
            Paused,

            /// <summary>完了</summary>
            Completed,

            /// <summary>Kill</summary>
            Killed,
        }

        private TweenState _state = TweenState.Idle;
        private Action _complateAction;
        private Action _killAction;
        private int _loops = 1;
        private int _completedLoops;
        private LoopType _loopType;
        private float _loopInterval;
        private float _loopIntervalRemaining;
        private bool _isLoopRestartPending;
        private bool _isWaitingForLoopRestart;
        private Sequence _sequenceOwner;
        private bool _hasBegun;
        private bool _isForceCompleting;

        internal bool HasBegunInternal => _hasBegun;
        internal bool IsIdleInternal => _state == TweenState.Idle;
        internal bool HasSequenceOwnerInternal => _sequenceOwner != null;
        internal bool IsInfiniteLoopInternal => _loops == -1;
        protected bool IsCurrentCycleReversed => _loopType == LoopType.Yoyo && (_completedLoops % 2 == 1);
        protected bool IsFinalCycleReversed => _loopType == LoopType.Yoyo && ((_loops == -1 ? _completedLoops : _loops - 1) % 2 == 1);

        /// <summary>完了済みかどうか</summary>
        public bool IsComplete => _state == TweenState.Completed;

        /// <summary>Kill済みかどうか</summary>
        public bool IsKilled => _state == TweenState.Killed;

        /// <summary>一時停止中かどうか</summary>
        public bool IsPaused => _state == TweenState.Paused;

        /// <summary>完了時に自動回収するかどうか（PlayerがPoolに返却）</summary>
        public bool AutoKill { get; private set; } = true;

        /// <summary>このTweenの総再生時間</summary>
        public abstract float Duration { get; }

        /// <summary>このTweenの1周あたりの再生時間</summary>
        protected virtual float CycleDuration => Duration;

        /// <summary>
        /// 開始時処理（fromキャプチャなど）
        /// </summary>
        protected abstract void OnBegin();

        /// <summary>
        /// 進行処理
        /// </summary>
        /// <param name="deltaTime">今回進める時間（秒）</param>
        protected abstract void OnTick(float deltaTime);

        /// <summary>
        /// 強制完了時処理（最終状態へ遷移）
        /// </summary>
        protected abstract void OnForceComplete();

        /// <summary>
        /// 完了時処理
        /// </summary>
        protected virtual void OnComplete() { }

        /// <summary>
        /// Kill時の処理
        /// </summary>
        protected virtual void OnKill() { }

        /// <summary>
        /// Pause時の処理
        /// </summary>
        protected virtual void OnPause() { }

        /// <summary>
        /// Resume時の処理
        /// </summary>
        protected virtual void OnResume() { }

        /// <summary>
        /// Reset時の処理
        /// </summary>
        protected virtual void OnReset() { }

        /// <summary>
        /// 完了時に自動回収するかどうかを設定
        /// </summary>
        /// <param name="autoKill">完了後に自動回収する場合は true</param>
        public Tween SetAutoKill(bool autoKill) {
            AutoKill = autoKill;
            return this;
        }

        /// <summary>
        /// loop方式を指定して無限loopを設定
        /// </summary>
        /// <param name="loopType">サイクル間の再生方式</param>
        public Tween SetLoops(LoopType loopType = LoopType.Restart) {
            return SetLoops(-1, loopType);
        }

        /// <summary>
        /// loop回数とloop方式を設定
        /// </summary>
        /// <param name="loops">総サイクル数（無限に再生する場合は -1）</param>
        /// <param name="loopType">サイクル間の再生方式</param>
        public Tween SetLoops(int loops, LoopType loopType = LoopType.Restart) {
            if (loops == 0 || loops < -1) {
                throw new ArgumentOutOfRangeException(nameof(loops));
            }

            if (!IsIdleInternal) {
                throw new InvalidOperationException("Loops must be set before play.");
            }

            if (HasSequenceOwnerInternal) {
                throw new InvalidOperationException("Loops must be set before the tween is added to a sequence.");
            }

            if (!SupportsLoopType(loopType)) {
                throw new NotSupportedException($"Unsupported loop type: {loopType}");
            }

            _loops = loops;
            _loopType = loopType;
            return this;
        }

        /// <summary>
        /// loop完了後から次のloop開始までの待機時間を設定
        /// </summary>
        /// <param name="seconds">サイクル間の待機時間（秒）</param>
        public Tween SetLoopInterval(float seconds) {
            if (seconds < 0.0f || float.IsNaN(seconds) || float.IsInfinity(seconds)) {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            if (!IsIdleInternal) {
                throw new InvalidOperationException("Loop interval must be set before play.");
            }

            if (HasSequenceOwnerInternal) {
                throw new InvalidOperationException("Loop interval must be set before the tween is added to a sequence.");
            }

            _loopInterval = seconds;
            return this;
        }

        /// <summary>
        /// 完了時コールバックを追加
        /// </summary>
        /// <param name="callback">追加するコールバック</param>
        public Tween OnComplete(Action callback) {
            _complateAction += callback;
            return this;
        }

        /// <summary>
        /// Cancel（Kill）時コールバックを追加
        /// </summary>
        /// <param name="callback">追加するコールバック</param>
        public Tween OnCancel(Action callback) {
            _killAction += callback;
            return this;
        }

        /// <summary>
        /// Kill時コールバックを追加
        /// </summary>
        /// <param name="callback">追加するコールバック</param>
        public Tween OnKill(Action callback) {
            _killAction += callback;
            return this;
        }

        /// <summary>
        /// 一時停止
        /// </summary>
        public void Pause() {
            if (_state == TweenState.Playing) {
                _state = TweenState.Paused;
                OnPause();
            }
        }

        /// <summary>
        /// 再開
        /// </summary>
        public void Resume() {
            if (_state == TweenState.Paused) {
                _state = TweenState.Playing;
                OnResume();
            }
        }

        /// <summary>
        /// 強制完了（最終状態まで到達）
        /// </summary>
        public void ForceComplete() {
            if (_isForceCompleting || (_state != TweenState.Playing && _state != TweenState.Paused)) {
                return;
            }

            _state = TweenState.Playing;
            _isLoopRestartPending = false;
            _isWaitingForLoopRestart = false;
            _loopIntervalRemaining = 0.0f;
            _isForceCompleting = true;
            try {
                OnForceComplete();
                CompleteInternal();
            } finally {
                _isForceCompleting = false;
            }
        }

        /// <summary>
        /// Kill
        /// </summary>
        public void Kill() {
            if (_state == TweenState.Killed) {
                return;
            }

            _state = TweenState.Killed;
            OnKill();
            _killAction?.Invoke();
        }

        /// <summary>
        /// 再生開始（Playerが呼び出し）
        /// </summary>
        public void BeginInternal() {
            if (_state != TweenState.Idle) {
                return;
            }

            _state = TweenState.Playing;
            if (!_isLoopRestartPending || !_hasBegun) {
                _hasBegun = true;
                OnBegin();
            }

            _isLoopRestartPending = false;
        }

        /// <summary>
        /// Tick更新（Playerが呼び出し）
        /// </summary>
        /// <param name="deltaTime">今回進める時間（秒）</param>
        public void TickInternal(float deltaTime) {
            if (_state != TweenState.Playing) {
                return;
            }

            if (deltaTime <= 0.0f) {
                return;
            }

            OnTick(deltaTime);
        }

        /// <summary>
        /// Pool返却前に初期状態へ戻す（Playerが呼び出し）
        /// </summary>
        public void ResetInternal() {
            _state = TweenState.Idle;
            AutoKill = true;
            _complateAction = null;
            _killAction = null;
            _loops = 1;
            _completedLoops = 0;
            _loopType = LoopType.Restart;
            _loopInterval = 0.0f;
            _loopIntervalRemaining = 0.0f;
            _isLoopRestartPending = false;
            _isWaitingForLoopRestart = false;
            _sequenceOwner = null;
            _hasBegun = false;
            OnReset();
        }

        /// <summary>
        /// loop再開前の準備
        /// </summary>
        protected virtual void OnPrepareForLoopRestart() { }

        /// <summary>
        /// loop開始時の状態を反映
        /// </summary>
        protected virtual void OnApplyLoopStartState() { }

        /// <summary>
        /// 指定loop方式をサポートしているか
        /// </summary>
        /// <param name="loopType">サイクル間の再生方式</param>
        protected virtual bool SupportsLoopType(LoopType loopType) {
            return loopType == LoopType.Restart || loopType == LoopType.Yoyo;
        }

        /// <summary>
        /// loop間の待機時間を消費し、補間へ渡す残り時間を返す
        /// </summary>
        /// <param name="deltaTime">今回進める時間（秒）</param>
        protected float ConsumeLoopInterval(float deltaTime) {
            if (IsKilled || IsPaused || IsComplete) {
                return 0.0f;
            }

            if (!_isWaitingForLoopRestart) {
                return deltaTime;
            }

            var consumedTime = Math.Min(deltaTime, _loopIntervalRemaining);
            _loopIntervalRemaining -= consumedTime;
            deltaTime -= consumedTime;

            if (_loopIntervalRemaining > 0.0f) {
                return 0.0f;
            }

            _isWaitingForLoopRestart = false;
            RestartLoopInternal();
            return _state == TweenState.Playing ? deltaTime : 0.0f;
        }

        /// <summary>
        /// Sequence 所有者を設定
        /// </summary>
        /// <param name="owner">子 Tween を所有するシーケンス</param>
        internal void SetSequenceOwnerInternal(Sequence owner) {
            _sequenceOwner = owner;
        }

        /// <summary>
        /// 指定した Sequence が所有者の場合のみ関連付けを解除
        /// </summary>
        /// <param name="owner">子 Tween を所有するシーケンス</param>
        internal void ClearSequenceOwnerInternal(Sequence owner) {
            if (_sequenceOwner == owner) {
                _sequenceOwner = null;
            }
        }

        /// <summary>
        /// loop開始時の状態を反映
        /// </summary>
        internal void ApplyLoopStartStateInternal() {
            if (_hasBegun && !IsKilled) {
                OnApplyLoopStartState();
            }
        }

        /// <summary>
        /// loop再開前の準備
        /// </summary>
        internal void PrepareForLoopRestartInternal() {
            _state = TweenState.Idle;
            _isLoopRestartPending = true;
            _isWaitingForLoopRestart = false;
            _loopIntervalRemaining = 0.0f;
            OnPrepareForLoopRestart();
        }

        /// <summary>
        /// 親Sequenceのloop再開に合わせて先頭状態から再開する
        /// </summary>
        internal void RestartFromBeginningInternal() {
            if (IsKilled) {
                return;
            }

            _state = TweenState.Idle;
            _completedLoops = 0;
            _isLoopRestartPending = true;
            _isWaitingForLoopRestart = false;
            _loopIntervalRemaining = 0.0f;
            OnPrepareForLoopRestart();
        }

        /// <summary>
        /// 1周分の完了処理を実行
        /// </summary>
        protected bool CompleteCycleInternal() {
            if (_state == TweenState.Completed || _state == TweenState.Killed) {
                return true;
            }

            if (_state != TweenState.Playing) {
                return true;
            }

            if (ShouldContinueLoop()) {
                _completedLoops++;
                if (_loopInterval > 0.0f) {
                    _loopIntervalRemaining = _loopInterval;
                    _isWaitingForLoopRestart = true;
                }
                else {
                    RestartLoopInternal();
                }

                return false;
            }

            CompleteInternal();
            return true;
        }

        /// <summary>
        /// loop適用後の総再生時間を返す
        /// </summary>
        /// <param name="cycleDuration">待機時間を含まない 1 サイクルの長さ（秒）</param>
        protected float GetDurationWithLoops(float cycleDuration) {
            if (_loops == -1) {
                return float.PositiveInfinity;
            }

            return (cycleDuration * _loops) + (_loopInterval * Math.Max(0, _loops - 1));
        }

        /// <summary>
        /// 次のloopを開始する
        /// </summary>
        private void RestartLoopInternal() {
            PrepareForLoopRestartInternal();
            ApplyLoopStartStateInternal();
            BeginInternal();
        }

        /// <summary>
        /// loopを継続するかを判定
        /// </summary>
        private bool ShouldContinueLoop() {
            if (CycleDuration <= 0.0f) {
                return false;
            }

            if (_loopType != LoopType.Restart && _loopType != LoopType.Yoyo) {
                throw new NotSupportedException($"Unsupported loop type: {_loopType}");
            }

            return _loops == -1 || (_completedLoops + 1) < _loops;
        }

        /// <summary>
        /// 最終完了状態へ遷移して完了処理を実行
        /// </summary>
        protected void CompleteInternal() {
            if (_state == TweenState.Completed || _state == TweenState.Killed) {
                return;
            }

            if (_state != TweenState.Playing) {
                return;
            }

            _state = TweenState.Completed;
            OnComplete();
            _complateAction?.Invoke();
        }
    }
}
