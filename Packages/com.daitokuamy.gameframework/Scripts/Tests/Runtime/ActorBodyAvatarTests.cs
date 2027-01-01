using System;
using System.Reflection;
using GameFramework.ActorSystem;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameFramework.Tests {
    /// <summary>
    /// 素体ごとのスロット定義とパーツの寿命を検証する
    /// </summary>
    public sealed class ActorBodyAvatarTests {
        /// <summary>
        /// メッシュ以外の値を適用して解除するResolver
        /// </summary>
        private sealed class LayerResolver : AvatarComponent.IResolver<int> {
            private int _layer;
            private int _previousLayer;

            /// <inheritdoc/>
            public string Key { get; private set; }

            /// <inheritdoc/>
            public void Initialize(string key, int value) {
                Key = key;
                _layer = value;
            }

            /// <inheritdoc/>
            public void Setup(ActorBody owner) {
                _previousLayer = owner.GameObject.layer;
                owner.GameObject.layer = _layer;
            }

            /// <inheritdoc/>
            public void Cleanup(ActorBody owner) {
                owner.GameObject.layer = _previousLayer;
            }
        }

        /// <summary>
        /// 初期メッシュの差し替え、解除、個別復元と破棄を検証する
        /// </summary>
        [Test]
        public void ChangePart_ReplacesAndRestoresDefaultMesh() {
            var root = new GameObject("Body");
            var original = new GameObject("Original");
            var replacement = new GameObject("Replacement");
            try {
                AddSlot(root, "Head", original);
                using var body = new ActorBody(root, new ActorBody3DBuilder());
                var avatar = body.GetBodyComponent<AvatarComponent>();
                var meshes = root.transform.Find("Head");
                Assert.That(meshes.GetChild(0).name, Does.StartWith(original.name));
                avatar.ChangePart<MeshAvatarResolver, GameObject>("Head", replacement);
                Assert.That(meshes.childCount, Is.EqualTo(1));
                Assert.That(meshes.GetChild(0).name, Does.StartWith(replacement.name));
                avatar.RemovePart("Head");
                Assert.That(meshes.childCount, Is.Zero);
                avatar.ResetPart("Head");
                Assert.That(meshes.GetChild(0).name, Does.StartWith(original.name));
                body.Dispose();
                Assert.That(meshes.childCount, Is.Zero);
            }
            finally {
                Object.Destroy(original);
                Object.Destroy(replacement);
            }
        }

        /// <summary>
        /// 未設定の部位も変更でき、一括復元時に空へ戻ることを検証する
        /// </summary>
        [Test]
        public void ResetParts_RestoresEmptyAndOccupiedSlots() {
            var root = new GameObject("Body");
            var original = new GameObject("Original");
            try {
                AddSlot(root, "Head", original);
                AddSlot(root, "Layer");
                using var body = new ActorBody(root, new ActorBody3DBuilder());
                var avatar = body.GetBodyComponent<AvatarComponent>();
                Assert.That(avatar.GetSlotKeys(), Is.EquivalentTo(new[] { "Head", "Layer" }));
                Assert.That(avatar.GetPartKeys(), Is.EqualTo(new[] { "Head" }));
                avatar.RemovePart("Head");
                avatar.ChangePart<LayerResolver, int>("Layer", 3);
                Assert.That(root.layer, Is.EqualTo(3));
                avatar.ResetParts();
                Assert.That(root.layer, Is.Zero);
                Assert.That(avatar.GetPartKeys(), Is.EqualTo(new[] { "Head" }));
            }
            finally {
                Object.Destroy(original);
            }
        }

        /// <summary>
        /// どちらの変更経路でも未定義キーを拒否し、既存の適用状態を維持する
        /// </summary>
        [Test]
        public void ChangePart_RejectsUnknownKeys() {
            var root = new GameObject("Body");
            AddSlot(root, "Layer");
            using var body = new ActorBody(root, new ActorBody3DBuilder());
            var avatar = body.GetBodyComponent<AvatarComponent>();
            avatar.ChangePart<LayerResolver, int>("Layer", 4);
            Assert.Throws<ArgumentException>(() => avatar.ChangePart<LayerResolver, int>("Unknown", 1));
            Assert.Throws<ArgumentException>(() => avatar.ChangePart(new MeshAvatarResolver("Unknown", root)));
            Assert.That(root.layer, Is.EqualTo(4));
            Assert.That(avatar.GetPartKeys(), Is.EqualTo(new[] { "Layer" }));
        }

        /// <summary>
        /// Inspectorで設定するスロットと初期Prefabを用意する
        /// </summary>
        /// <param name="root">スロットを追加する素体</param>
        /// <param name="key">定義するキー</param>
        /// <param name="prefab">初期表示するPrefab</param>
        private static void AddSlot(GameObject root, string key, GameObject prefab = null) {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var child = new GameObject(key);
            child.transform.SetParent(root.transform, false);
            var slot = child.AddComponent<MeshAvatarSlot>();
            typeof(AvatarSlot).GetField("_key", flags).SetValue(slot, key);
            typeof(MeshAvatarSlot).GetField("_defaultPrefab", flags).SetValue(slot, prefab);
        }
    }
}
