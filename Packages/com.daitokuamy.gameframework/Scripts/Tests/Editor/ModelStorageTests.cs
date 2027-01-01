using System;
using GameFramework.Pooling;
using NUnit.Framework;

namespace GameFramework.Tests {
    /// <summary>
    /// ID 付きモデルの登録と解放を検証する
    /// </summary>
    public sealed class ModelStorageTests {
        /// <summary>
        /// 基底クラスを持たないモデルを指定 ID で管理できることを検証する
        /// </summary>
        [Test]
        public void SpecifiedId_TracksPlainModelAndReleasesItOnce() {
            using var storage = new IdModelStorage<int, TestModel>();
            var model = storage.Create<TestModel>(12);

            Assert.That(model.Id, Is.EqualTo(12));
            Assert.That(storage.Get(12), Is.SameAs(model));
            Assert.Throws<ArgumentException>(() => storage.Create<TestModel>(12));
            Assert.Throws<ArgumentException>(() => storage.Add(13, model));
            Assert.That(storage.Get(12), Is.SameAs(model));

            storage.Delete(12);
            storage.Clear();
            Assert.That(storage.Items, Is.Empty);
            Assert.That(model.DisposeCount, Is.EqualTo(1));
        }

        /// <summary>
        /// 自動採番で登録順を保ち、全解除で採番を戻すことを検証する
        /// </summary>
        [Test]
        public void AutoId_RemovesOnlyDeletedModelAndResetsIdOnClear() {
            using var storage = new AutoIdModelStorage<TestModel>(startId: 5);
            var first = storage.Create<TestModel>();
            var second = storage.Create<TestModel>();
            var items = storage.Items;

            storage.Delete(first.Id);
            var third = storage.Create<TestModel>();
            Assert.That(third.Id, Is.EqualTo(7));
            Assert.That(items, Is.EqualTo(new[] { second, third }));

            storage.Clear();
            Assert.That(items, Is.Empty);
            Assert.That(second.DisposeCount, Is.EqualTo(1));
            Assert.That(third.DisposeCount, Is.EqualTo(1));
            Assert.That(storage.Create<TestModel>().Id, Is.EqualTo(5));
        }

        /// <summary>
        /// プールから取得したモデルを返却し、再生成時に新しい ID を割り当てることを検証する
        /// </summary>
        [Test]
        public void PooledModel_ReturnsToItsPoolAndReceivesNewId() {
            using var pool = new ObjectPool<TestModel>(() => new TestModel(), actionOnDestroy: model => model.Dispose());
            using var storage = new AutoIdModelStorage<TestModel>();
            var model = storage.Create(pool);
            var id = model.Id;

            storage.Delete(id);
            Assert.That(pool.InactiveCount, Is.EqualTo(1));
            Assert.That(model.DisposeCount, Is.Zero);

            var reused = storage.Create(pool);
            Assert.That(reused, Is.SameAs(model));
            Assert.That(reused.Id, Is.Not.EqualTo(id));
            Assert.That(storage.Get(id), Is.Null);

            storage.Dispose();
            Assert.That(pool.InactiveCount, Is.EqualTo(1));
            pool.Dispose();
            Assert.That(model.DisposeCount, Is.EqualTo(1));
        }

        /// <summary>
        /// ID 付きのテストモデル
        /// </summary>
        private sealed class TestModel : IIdModel<int>, IDisposable {
            /// <inheritdoc/>
            public int Id { get; private set; }
            /// <summary>解放された回数</summary>
            public int DisposeCount { get; private set; }

            /// <inheritdoc/>
            public void SetId(int id) => Id = id;

            /// <inheritdoc/>
            public void Dispose() => DisposeCount++;
        }
    }
}
