using System.Collections.Generic;
using NUnit.Framework;

namespace GameFramework.Tests {
    /// <summary>
    /// 購読通知の配信順を検証する
    /// </summary>
    public sealed class ObservableTests {
        /// <summary>
        /// 通知中の代入を即時反映し、購読者には変更順に通知することを検証する
        /// </summary>
        [Test]
        public void Property_ReentrantAssignment_NotifiesInOrderAndEndsAtCurrentValue() {
            var property = new ObservableProperty<int>(0);
            IReadOnlyObservableProperty<int> readOnly = property;
            var values = new List<int>();
            var currentValues = new List<int>();

            using var writer = readOnly.Subscribe(value => {
                if (value == 1) {
                    property.Value = 2;
                }
            });
            using var reader = readOnly.Subscribe(value => {
                values.Add(value);
                currentValues.Add(readOnly.Value);
            });

            property.Value = 1;
            property.Value = 2;

            Assert.That(values, Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(currentValues, Is.EqualTo(new[] { 0, 2, 2 }));
            Assert.That(values[values.Count - 1], Is.EqualTo(readOnly.Value));
        }

        /// <summary>
        /// 通知中の発火を、現在の通知が終わってから配信することを検証する
        /// </summary>
        [Test]
        public void Event_ReentrantInvocation_NotifiesInOrder() {
            var observableEvent = new ObservableEvent<int>();
            IReadOnlyObservableEvent<int> readOnly = observableEvent;
            var values = new List<int>();

            using var publisher = readOnly.Subscribe(value => {
                if (value == 1) {
                    observableEvent.Invoke(2);
                }
            });
            using var subscriber = readOnly.Subscribe(values.Add);

            observableEvent.Invoke(1);

            Assert.That(values, Is.EqualTo(new[] { 1, 2 }));
        }
    }
}
