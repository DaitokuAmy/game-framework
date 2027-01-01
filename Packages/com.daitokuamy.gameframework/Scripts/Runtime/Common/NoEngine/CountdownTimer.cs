using System;

namespace GameFramework {
    /// <summary>開始時刻と継続時間から残り時間を計算するカウントダウンタイマー</summary>
    /// <remarks>呼び出し側が必要な頻度で Update を呼び、時計の時刻を残り時間に反映する</remarks>
    public sealed class CountdownTimer {
        private readonly ISystemClock _systemClock;
        private readonly ObservableProperty<float> _remainingSeconds = new(0.0f);

        /// <summary>残り時間（秒）</summary>
        public IReadOnlyObservableProperty<float> RemainingSeconds => _remainingSeconds;
        /// <summary>開始時点の Unix 時刻（ミリ秒）</summary>
        public long StartedAtUnixTimeMilliseconds { get; private set; }
        /// <summary>カウントダウンの継続時間（秒）</summary>
        public float DurationSeconds { get; private set; }
        /// <summary>開始または復元済みか</summary>
        public bool IsStarted { get; private set; }
        /// <summary>開始または復元済みで、残り時間がゼロか</summary>
        public bool IsExpired => IsStarted && _remainingSeconds.Value <= 0.0f;

        /// <summary>指定した時計を使ってタイマーを作成する</summary>
        /// <param name="systemClock">現在時刻を提供する時計</param>
        public CountdownTimer(ISystemClock systemClock) {
            _systemClock = systemClock ?? throw new ArgumentNullException(nameof(systemClock));
        }

        /// <summary>現在時刻からカウントダウンを開始する</summary>
        /// <param name="durationSeconds">継続時間（秒）</param>
        public void Start(float durationSeconds) {
            var now = _systemClock.CurrentUnixTimeMilliseconds;
            Configure(now, durationSeconds, now);
        }

        /// <summary>指定した開始時刻と継続時間でカウントダウンを復元する</summary>
        /// <param name="startedAtUnixTimeMilliseconds">開始時点の Unix 時刻（ミリ秒）</param>
        /// <param name="durationSeconds">継続時間（秒）</param>
        public void Set(long startedAtUnixTimeMilliseconds, float durationSeconds) {
            Configure(startedAtUnixTimeMilliseconds, durationSeconds, _systemClock.CurrentUnixTimeMilliseconds);
        }

        /// <summary>時計の現在時刻から残り時間を更新する</summary>
        public void Update() {
            if (IsStarted) {
                UpdateRemainingSeconds(_systemClock.CurrentUnixTimeMilliseconds);
            }
        }

        /// <summary>カウントダウンを未開始の状態に戻す</summary>
        public void Clear() {
            IsStarted = false;
            StartedAtUnixTimeMilliseconds = 0L;
            DurationSeconds = 0.0f;
            _remainingSeconds.Value = 0.0f;
        }

        /// <summary>タイマーを設定し、残り時間を反映する</summary>
        /// <param name="startedAtUnixTimeMilliseconds">開始時点の Unix 時刻（ミリ秒）</param>
        /// <param name="durationSeconds">継続時間（秒）</param>
        /// <param name="currentUnixTimeMilliseconds">現在の Unix 時刻（ミリ秒）</param>
        private void Configure(long startedAtUnixTimeMilliseconds, float durationSeconds, long currentUnixTimeMilliseconds) {
            if (durationSeconds < 0.0f || float.IsNaN(durationSeconds) || float.IsInfinity(durationSeconds)) {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            }

            StartedAtUnixTimeMilliseconds = startedAtUnixTimeMilliseconds;
            DurationSeconds = durationSeconds;
            IsStarted = true;
            UpdateRemainingSeconds(currentUnixTimeMilliseconds);
        }

        /// <summary>残り時間をゼロから継続時間までの範囲に収めて更新する</summary>
        /// <param name="currentUnixTimeMilliseconds">現在の Unix 時刻（ミリ秒）</param>
        private void UpdateRemainingSeconds(long currentUnixTimeMilliseconds) {
            var elapsedSeconds = (currentUnixTimeMilliseconds - (double)StartedAtUnixTimeMilliseconds) / 1000.0;
            var remainingSeconds = DurationSeconds - elapsedSeconds;
            _remainingSeconds.Value = (float)Math.Min(DurationSeconds, Math.Max(0.0, remainingSeconds));
        }
    }
}
