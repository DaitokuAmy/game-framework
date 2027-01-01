using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameFramework.Tests {
    /// <summary>時計に基づくカウントダウンの回帰テスト</summary>
    public sealed class CountdownTimerTests {
        /// <summary>現在時刻を指定できるテスト用の時計</summary>
        private sealed class TestClock : ISystemClock {
            /// <inheritdoc/>
            public DateTimeOffset UtcNow => DateTimeOffset.FromUnixTimeMilliseconds(CurrentUnixTimeMilliseconds);
            /// <inheritdoc/>
            public long CurrentUnixTimeMilliseconds { get; set; }
        }

        /// <summary>保存した開始時刻と継続時間から残り時間を復元することを検証する</summary>
        [Test]
        public void Set_RestoresTimeElapsedSinceSavedStart() {
            var clock = new TestClock { CurrentUnixTimeMilliseconds = 421_000 };
            var timer = new CountdownTimer(clock);
            var values = new List<float>();
            using var subscription = timer.RemainingSeconds.Subscribe(values.Add);

            timer.Set(1_000, 600.0f);
            Assert.That(timer.IsStarted, Is.True);
            Assert.That(timer.IsExpired, Is.False);

            clock.CurrentUnixTimeMilliseconds = 601_000;
            timer.Update();

            Assert.That(timer.IsExpired, Is.True);
            Assert.That(values, Is.EqualTo(new[] { 0.0f, 180.0f, 0.0f }));
        }

        /// <summary>未開始と期限切れを区別できることを検証する</summary>
        [Test]
        public void Clear_ResetsExpiredTimerToNotStarted() {
            var clock = new TestClock { CurrentUnixTimeMilliseconds = 1_000 };
            var timer = new CountdownTimer(clock);
            Assert.That(timer.IsExpired, Is.False);

            timer.Start(0.0f);
            Assert.That(timer.StartedAtUnixTimeMilliseconds, Is.EqualTo(1_000));
            Assert.That(timer.IsExpired, Is.True);

            timer.Clear();
            timer.Update();

            Assert.That(timer.IsStarted, Is.False);
            Assert.That(timer.IsExpired, Is.False);
            Assert.That(timer.RemainingSeconds.Value, Is.Zero);
        }

        /// <summary>開始時刻より前の現在時刻でも残り時間が設定値を超えないことを検証する</summary>
        [Test]
        public void Update_WhenClockMovesBeforeStart_ClampsToDuration() {
            var clock = new TestClock { CurrentUnixTimeMilliseconds = 1_000 };
            var timer = new CountdownTimer(clock);
            timer.Start(5.0f);

            clock.CurrentUnixTimeMilliseconds = 0;
            timer.Update();

            Assert.That(timer.RemainingSeconds.Value, Is.EqualTo(5.0f));
        }
    }
}
