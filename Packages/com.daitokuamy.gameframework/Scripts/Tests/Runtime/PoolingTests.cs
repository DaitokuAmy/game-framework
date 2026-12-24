using System;
using System.Collections;
using System.Collections.Generic;
using GameFramework.Pooling;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameFramework.Tests {
    /// <summary>
    /// プールの貸し出し、返却、破棄を検証する
    /// </summary>
    public sealed class PoolingTests {
        /// <summary>
        /// 貸し出し中と返却済みの要素の保持と破棄を検証する
        /// </summary>
        [Test]
        public void ObjectPool_TracksLoansAndCanDestroyActiveItems() {
            var destroyed = new List<object>();
            using var pool = new ObjectPool<object>(() => new object(), actionOnDestroy: destroyed.Add, collectionCheck: true, maxSize: 2);
            pool.Prewarm(3);
            Assert.That(pool.InactiveCount, Is.EqualTo(2));

            var first = pool.Get();
            var second = pool.Get();
            Assert.That(pool.ActiveCount, Is.EqualTo(2));
            Assert.That(pool.Contains(first), Is.True);

            pool.Release(first);
            Assert.That(pool.Contains(first), Is.True);
            Assert.Throws<InvalidOperationException>(() => pool.Release(first));
            pool.Clear();
            Assert.That(destroyed, Is.EqualTo(new[] { first }));
            Assert.That(pool.ActiveCount, Is.EqualTo(1));

            pool.Clear(clearActive: true);
            pool.Release(second);
            Assert.That(pool.ActiveCount, Is.Zero);
            Assert.That(destroyed, Is.EqualTo(new[] { first, second }));
        }

        /// <summary>
        /// キーを指定せず要素を元のプールへ返せることを検証する
        /// </summary>
        [Test]
        public void KeyedPool_ReleasesToTheOwningPoolWithoutAKey() {
            using var pool = new KeyedObjectPool<int, object>(key => new ObjectPool<object, int>(key, _ => new object()));
            var first = pool.Get(1);
            var second = pool.Get(2);

            pool.Release(2, first);
            Assert.That(pool.GetPool(1).ActiveCount, Is.EqualTo(1));
            pool.Release(first);
            Assert.That(pool.GetPool(1).InactiveCount, Is.EqualTo(1));
            Assert.That(pool.Get(1), Is.SameAs(first));
            Assert.That(pool.GetPool(2).Contains(second), Is.True);
        }

        /// <summary>
        /// テンプレートから生成したインスタンスの再利用と破棄を検証する
        /// </summary>
        [UnityTest]
        public IEnumerator TemplatePool_ReparentsReuseAndDestroysActiveInstances() {
            var root = new GameObject("Template root");
            var template = new GameObject("Template").transform;
            template.SetParent(root.transform);
            using var pool = new TemplateObjectPool<int, Transform>(_ => template);
            try {
                var instance = pool.Get(1);
                Assert.That(template.gameObject.activeSelf, Is.False);
                Assert.That(instance.gameObject.activeSelf, Is.True);

                instance.SetParent(null);
                pool.Release(instance);
                Assert.That(instance.parent, Is.SameAs(root.transform));
                Assert.That(instance.gameObject.activeSelf, Is.False);
                Assert.That(pool.Get(1), Is.SameAs(instance));

                pool.Dispose();
                yield return null;
                Assert.That(instance == null, Is.True);
                Assert.That(template != null, Is.True);
            }
            finally {
                Object.Destroy(root);
            }
        }
    }
}
