using System.Collections.Generic;
using GameFramework.ActorSystem;
using NUnit.Framework;
using UnityEngine;

namespace GameFramework.Tests {
    /// <summary>
    /// ActorBodyの構成変更とオプションの3D構成を検証する
    /// </summary>
    public sealed class ActorBodyCompositionTests {
        /// <summary>
        /// 標準構成のあとに追加するコンポーネント
        /// </summary>
        private sealed class AdditionalActorBodyComponent : ActorBodyComponent {
        }

        /// <summary>
        /// 標準構成を参照して追加構成を組み立てるBuilder
        /// </summary>
        private sealed class ExtendedBodyBuilder : ActorBody3DBuilder {
            /// <inheritdoc/>
            protected override void BuildInternal(ActorBody body, GameObject gameObject) {
                Assert.That(body.GetBodyComponent<MeshComponent>(), Is.Not.Null);
                Assert.That(body.GetBodyComponent<ColliderComponent>(), Is.SameAs(gameObject.GetComponent<ColliderComponent>()));
                Assert.That(gameObject.GetComponent<ColliderComponent>(), Is.Not.Null);
                body.AddBodyComponent(new AdditionalActorBodyComponent());
            }
        }

        /// <summary>
        /// 標準構成の登録後に派生Builderがコンポーネントを追加できることを検証する
        /// </summary>
        [Test]
        public void ActorBody3DBuilder_BuildsDerivedComponentsAfterStandardComponents() {
            var root = new GameObject("Extended 3D Body");
            root.AddComponent<Rigidbody>().isKinematic = true;
            using var body = new ActorBody(root, new ExtendedBodyBuilder());
            Assert.That(body.GetBodyComponent<AdditionalActorBodyComponent>().Body, Is.SameAs(body));
        }

        /// <summary>
        /// Meshなしで初期構成と階層変更がColliderと表示状態に反映されることを検証する
        /// </summary>
        [Test]
        public void NotifyCompositionChanged_RefreshesBodyWithoutMesh() {
            var root = new GameObject("Body");
            root.AddComponent<Rigidbody>().isKinematic = true;
            var originalCollider = CreatePart(root.transform, "Original");
            using var body = new ActorBody(root);
            Assert.That(body.GetBodyComponent<MeshComponent>(), Is.Null);
            Assert.That(body.GetBodyComponent<ColliderComponent>(), Is.Null);

            body.IsVisible = false;
            Assert.That(originalCollider.GetComponent<Renderer>().enabled, Is.False);

            var colliderRoot = new GameObject("Collider Body");
            var colliderComponent = colliderRoot.AddComponent<ColliderComponent>();
            var initialCollider = CreatePart(colliderRoot.transform, "Initial");
            using var colliderBody = new ActorBody(colliderRoot);
            Assert.That(colliderComponent.GetColliders("Initial"), Is.EqualTo(new[] { initialCollider }));

            colliderBody.IsVisible = false;
            var addedCollider = CreatePart(colliderRoot.transform, "Added");
            colliderBody.NotifyCompositionChanged();
            Assert.That(colliderComponent.GetColliders("Added"), Is.EqualTo(new[] { addedCollider }));
            Assert.That(addedCollider.GetComponent<Renderer>().enabled, Is.False);

            colliderBody.IsVisible = true;
            Assert.That(addedCollider.GetComponent<Renderer>().enabled, Is.True);
            addedCollider.transform.SetParent(root.transform);
            colliderBody.NotifyCompositionChanged();
            Assert.That(colliderComponent.GetColliders("Added"), Is.Empty);
        }

        /// <summary>
        /// Meshパーツの追加と削除が完了するたびに構成変更が一度通知されることを検証する
        /// </summary>
        [Test]
        public void ActorBody3DBuilder_RefreshesColliderAfterMeshChanges() {
            var root = new GameObject("3D Body");
            root.AddComponent<Rigidbody>().isKinematic = true;
            using var body = new ActorBody(root, new ActorBody3DBuilder());
            var meshComponent = body.GetBodyComponent<MeshComponent>();
            var colliderComponent = body.GetBodyComponent<ColliderComponent>();
            var collider = CreatePart(root.transform, "Part");
            collider.transform.SetParent(null);

            var notifications = new List<string>();
            var part = collider.gameObject;
            var meshParts = part.AddComponent<MeshParts>();
            var materialComponent = body.GetBodyComponent<MaterialComponent>();
            var materialRefreshCount = 0;
            using var materialSubscription = materialComponent.RefreshedEvent.Subscribe(() => materialRefreshCount++);

            using var meshRefreshScope = new DisposableScope();
            meshComponent.RefreshedEvent.Subscribe(() => notifications.Add("Mesh refreshed")).RegisterTo(meshRefreshScope);
            using var addedMeshSubscription = meshComponent.AddedMeshPartsEvent.Subscribe(addedMeshParts => {
                Assert.That(addedMeshParts, Is.SameAs(meshParts));
                notifications.Add("Mesh added");
            });
            using var addedPartSubscription = meshComponent.AddedPartsEvent.Subscribe(addedPart => {
                Assert.That(addedPart, Is.SameAs(part));
                notifications.Add("Part added");
            });
            using var removedMeshSubscription = meshComponent.RemovedMeshPartsEvent.Subscribe(removedMeshParts => {
                Assert.That(removedMeshParts, Is.SameAs(meshParts));
                notifications.Add("Mesh removed");
            });
            using var removedPartSubscription = meshComponent.RemovedPartsEvent.Subscribe(removedPart => {
                Assert.That(removedPart, Is.SameAs(part));
                Assert.That(removedPart != null, Is.True);
                notifications.Add("Part removed");
            });
            using var compositionSubscription = body.ChangedCompositionEvent.Subscribe(() => notifications.Add("Composition changed"));
            meshComponent.IsVisible = false;
            meshComponent.MergeMeshes(collider.gameObject, "Part");
            Assert.That(notifications, Is.EqualTo(new[] { "Mesh added", "Part added", "Mesh refreshed", "Composition changed" }));
            Assert.That(materialRefreshCount, Is.EqualTo(1));
            Assert.That(body.IsVisible, Is.False);
            Assert.That(collider.GetComponent<Renderer>().enabled, Is.False);
            Assert.That(colliderComponent.GetColliders("Part"), Is.EqualTo(new[] { collider }));

            notifications.Clear();
            meshRefreshScope.Dispose();
            meshComponent.DeleteMergedMeshes(collider.gameObject);
            Assert.That(notifications, Is.EqualTo(new[] { "Mesh removed", "Part removed", "Composition changed" }));
            Assert.That(materialRefreshCount, Is.EqualTo(2));

            notifications.Clear();
            compositionSubscription.Dispose();
            body.NotifyCompositionChanged();
            Assert.That(notifications, Is.Empty);
            Assert.That(colliderComponent.GetColliders("Part"), Is.Empty);
        }

        /// <summary>
        /// Rendererと登録済みのColliderを含む子オブジェクトを作る
        /// </summary>
        /// <param name="parent">親Transform</param>
        /// <param name="key">Colliderの登録キー</param>
        private BoxCollider CreatePart(Transform parent, string key) {
            var part = new GameObject(key);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshRenderer>();
            var collider = part.AddComponent<BoxCollider>();
            part.AddComponent<ColliderParts>().infos = new[] {
                new ColliderParts.Info { key = key, colliders = new Collider[] { collider } },
            };
            return collider;
        }
    }
}
