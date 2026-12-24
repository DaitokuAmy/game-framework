using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameFramework.Tests {
    /// <summary>実行権、イベント、データ移行の回帰テスト</summary>
    public sealed class ExecutionAndMigrationTests {
        /// <summary>テスト用のデータ移行</summary>
        private sealed class Migration : IDataMigration<List<int>> {
            /// <inheritdoc/>
            public int FromVersion { get; }
            /// <inheritdoc/>
            public int ToVersion => FromVersion + 1;

            /// <summary>指定バージョンからの移行を作成する</summary>
            public Migration(int fromVersion) {
                FromVersion = fromVersion;
            }

            /// <inheritdoc/>
            public void Migrate(List<int> data) => data.Add(ToVersion);
        }

        /// <summary>テスト用のスキーマ</summary>
        private sealed class Schema : IDataSchema<List<int>> {
            /// <inheritdoc/>
            public int CurrentVersion => 2;
            /// <inheritdoc/>
            public IReadOnlyList<IDataMigration<List<int>>> Migrations { get; }

            /// <summary>指定された移行を登録する</summary>
            public Schema(params IDataMigration<List<int>>[] migrations) {
                Migrations = migrations;
            }
        }

        /// <summary>解放済みのハンドルで新しい実行権を解放できないことを検証する</summary>
        [Test]
        public void Gate_DisposedHandleCannotReleaseNewEntry() {
            var gate = new ExecutionGate<int>();
            Assert.That(gate.TryEnter(1, out var first), Is.True);
            using var firstEntry = first;
            Assert.That(gate.TryEnter(1, out _), Is.False);
            Assert.That(gate.TryEnter(2, out var second), Is.True);
            using var secondEntry = second;
            firstEntry.Dispose();

            Assert.That(gate.TryEnter(1, out var replacement), Is.True);
            using var replacementEntry = replacement;
            firstEntry.Dispose();

            Assert.That(gate.IsEntered(1), Is.True);
        }

        /// <summary>引数なしの再入発火も FIFO で配信されることを検証する</summary>
        [Test]
        public void Event_ReentrantInvocationDeliversInOrder() {
            var source = new ObservableEvent();
            IReadOnlyObservableEvent readOnly = source;
            var order = new List<int>();

            using var first = readOnly.Subscribe(() => {
                order.Add(1);
                if (order.Count == 1) {
                    source.Invoke();
                }
            });
            using var second = readOnly.Subscribe(() => order.Add(2));

            source.Invoke();

            Assert.That(order, Is.EqualTo(new[] { 1, 2, 1, 2 }));
        }

        /// <summary>登録順にかかわらずバージョン順に移行することを検証する</summary>
        [Test]
        public void Migration_AppliesStepsInVersionOrder() {
            var data = new List<int>();
            var runner = new DataMigrationRunner<List<int>>();
            var schema = new Schema(new Migration(1), new Migration(0));

            Assert.That(runner.Migrate(data, 0, schema, out var version), Is.True);
            Assert.That(version, Is.EqualTo(2));
            Assert.That(data, Is.EqualTo(new[] { 1, 2 }));
        }

        /// <summary>途中の移行が不足しているときにデータを変更しないことを検証する</summary>
        [Test]
        public void Migration_MissingStepLeavesDataUntouched() {
            var data = new List<int>();
            var runner = new DataMigrationRunner<List<int>>();
            var schema = new Schema(new Migration(0));

            Assert.Throws<InvalidOperationException>(() => runner.Migrate(data, 0, schema, out _));
            Assert.That(data, Is.Empty);
        }
    }
}
