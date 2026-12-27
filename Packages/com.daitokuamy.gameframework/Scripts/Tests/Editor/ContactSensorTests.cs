using System.Collections.Generic;
using GameFramework.CollisionSystem;
using NUnit.Framework;

namespace GameFramework.Tests {
    /// <summary>
    /// 接触センサーの観測と検出状態の変化を検証する
    /// </summary>
    public sealed class ContactSensorTests {
        /// <summary>
        /// 指定された観測を順番に返すQuery
        /// </summary>
        private sealed class TestQuery<TDetails> : IContactSensorQuery<TDetails> {
            private readonly Queue<ContactObservation<TDetails>> _observations;

            /// <summary>
            /// 観測結果を設定する
            /// </summary>
            /// <param name="observations">観測結果の順序</param>
            public TestQuery(params ContactObservation<TDetails>[] observations) {
                _observations = new Queue<ContactObservation<TDetails>>(observations);
            }

            /// <inheritdoc/>
            public ContactObservation<TDetails> Observe() => _observations.Dequeue();
        }

        /// <summary>
        /// 未観測と未検出を区別し、検出が継続している間も詳細を更新することを検証する
        /// </summary>
        [Test]
        public void Tick_TracksDetectionChangesAndLatestDetails() {
            var sensor = new ContactSensor<int>(new TestQuery<int>(ContactObservation<int>.NoDetection, ContactObservation<int>.Detected(0), ContactObservation<int>.Detected(42), ContactObservation<int>.NoDetection, ContactObservation<int>.NoDetection));

            Assert.That(sensor.Previous, Is.Null);
            Assert.That(sensor.Current, Is.Null);
            Assert.That(sensor.DidStartDetecting, Is.False);
            Assert.That(sensor.DidStopDetecting, Is.False);

            sensor.Tick();
            Assert.That(sensor.Previous, Is.Null);
            Assert.That(sensor.Current.Value.HasDetection, Is.False);
            Assert.That(sensor.Current.Value.TryGetDetails(out _), Is.False);

            sensor.Tick();
            Assert.That(sensor.DidStartDetecting, Is.True);
            Assert.That(sensor.Current.Value.TryGetDetails(out var first), Is.True);
            Assert.That(first, Is.Zero);

            sensor.Tick();
            Assert.That(sensor.DidStartDetecting, Is.False);
            Assert.That(sensor.DidStopDetecting, Is.False);
            Assert.That(sensor.Current.Value.TryGetDetails(out var latest), Is.True);
            Assert.That(latest, Is.EqualTo(42));

            sensor.Tick();
            Assert.That(sensor.DidStopDetecting, Is.True);
            Assert.That(sensor.Current.Value.HasDetection, Is.False);
            Assert.That(sensor.Previous.Value.TryGetDetails(out var lastDetection), Is.True);
            Assert.That(lastDetection, Is.EqualTo(42));

            sensor.Tick();
            Assert.That(sensor.DidStopDetecting, Is.False);
        }

        /// <summary>
        /// 初回検出を開始変化と扱わず、nullの詳細も検出を表せることを検証する
        /// </summary>
        [Test]
        public void Tick_FirstDetectionWithNullDetailsIsNotATransition() {
            var sensor = new ContactSensor<string>(new TestQuery<string>(ContactObservation<string>.Detected(null)));

            sensor.Tick();

            Assert.That(sensor.Previous, Is.Null);
            Assert.That(sensor.DidStartDetecting, Is.False);
            Assert.That(sensor.DidStopDetecting, Is.False);
            Assert.That(sensor.Current.Value.TryGetDetails(out var details), Is.True);
            Assert.That(details, Is.Null);
        }
    }
}
