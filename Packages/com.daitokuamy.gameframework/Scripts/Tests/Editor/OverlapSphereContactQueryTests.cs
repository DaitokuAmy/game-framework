using System.Collections.Generic;
using GameFramework.CollisionSystem;
using NUnit.Framework;
using UnityEngine;

namespace GameFramework.Tests {
    /// <summary>
    /// 球の重なり観測とCollider一覧の保持を検証する
    /// </summary>
    public sealed class OverlapSphereContactQueryTests {
        private GameObject _root;

        /// <summary>
        /// テストで作成したオブジェクトを破棄する
        /// </summary>
        [TearDown]
        public void DestroyObjects() {
            Object.DestroyImmediate(_root);
        }

        /// <summary>
        /// 複数ヒットを取得し、次の観測後も前回の一覧が保持されることを検証する
        /// </summary>
        [Test]
        public void Tick_TracksSphereAndPreservesPreviousColliders() {
            _root = new GameObject("Overlap sphere test");
            _root.transform.position = new Vector3(1000.0f, 1000.0f, 1000.0f);
            var origin = new GameObject("Origin").transform;
            origin.SetParent(_root.transform, false);
            origin.localRotation = Quaternion.Euler(0.0f, 90.0f, 0.0f);

            var center = origin.TransformPoint(Vector3.right * 3.0f);
            var first = CreateCollider(center + Vector3.right * 0.4f, 31);
            var second = CreateCollider(center - Vector3.right * 0.4f, 31);
            CreateCollider(center, 31).isTrigger = true;
            CreateCollider(center, 30);
            Physics.SyncTransforms();

            var sensor = new ContactSensor<IReadOnlyList<Collider>>(new OverlapSphereContactQuery(origin, Vector3.right * 3.0f, 0.75f, 1 << 31));
            sensor.Tick();
            Assert.That(sensor.Current.Value.TryGetDetails(out var firstHits), Is.True);
            Assert.That(firstHits, Is.EquivalentTo(new[] { first, second }));

            origin.position += Vector3.right * 0.7f;
            sensor.Tick();
            Assert.That(sensor.Current.Value.TryGetDetails(out var secondHits), Is.True);
            Assert.That(secondHits, Is.EqualTo(new[] { first }));
            Assert.That(sensor.Previous.Value.TryGetDetails(out var previousHits), Is.True);
            Assert.That(previousHits, Is.SameAs(firstHits));
            Assert.That(previousHits, Is.EquivalentTo(new[] { first, second }));

            origin.position += Vector3.right * 3.0f;
            sensor.Tick();
            Assert.That(sensor.DidStopDetecting, Is.True);
            Assert.That(sensor.Current.Value.TryGetDetails(out _), Is.False);
            Assert.That(secondHits, Is.EqualTo(new[] { first }));
            Assert.That(firstHits, Is.EquivalentTo(new[] { first, second }));
        }

        /// <summary>
        /// 指定位置に小さなColliderを生成する
        /// </summary>
        /// <param name="position">Colliderのワールド座標</param>
        /// <param name="layer">Colliderのレイヤー</param>
        private BoxCollider CreateCollider(Vector3 position, int layer) {
            var target = new GameObject("Target");
            target.transform.SetParent(_root.transform, false);
            target.transform.position = position;
            target.layer = layer;
            var collider = target.AddComponent<BoxCollider>();
            collider.size = Vector3.one * 0.1f;
            return collider;
        }
    }
}
