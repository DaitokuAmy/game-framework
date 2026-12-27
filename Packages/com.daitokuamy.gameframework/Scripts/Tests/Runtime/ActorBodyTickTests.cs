using System;
using System.Collections;
using System.Collections.Generic;
using GameFramework.ActorSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameFramework.Tests {
    /// <summary>
    /// ActorView経由のBody更新と寿命を検証する
    /// </summary>
    public sealed class ActorBodyTickTests {
        private sealed class TestActorBodyComponent : ActorBodyComponent {
            private readonly List<(string, float)> _ticks;

            public TestActorBodyComponent(List<(string, float)> ticks) {
                _ticks = ticks;
            }

            protected override void TickInternal(float deltaTime) => _ticks.Add(("Body", deltaTime));
            protected override void LateTickInternal(float deltaTime) => _ticks.Add(("Late Body", deltaTime));
        }

        private sealed class TestViewComponent : ActorViewComponent {
            private readonly List<(string, float)> _ticks;

            public TestViewComponent(List<(string, float)> ticks) {
                _ticks = ticks;
            }

            protected override void TickInternal(float deltaTime) => _ticks.Add(("Component", deltaTime));
            protected override void LateTickInternal(float deltaTime) => _ticks.Add(("Late Component", deltaTime));
        }

        private sealed class TestView : ActorView {
            private readonly List<(string, float)> _ticks;

            public List<string> Lifecycle { get; } = new();

            public TestView(List<(string, float)> ticks) {
                _ticks = ticks;
                AddComponent(new TestViewComponent(ticks));
            }

            protected override void AttachInternal() {
                Assert.That(Body, Is.Not.Null);
                Lifecycle.Add("Attach");
            }

            protected override void ActivateInternal(IScope scope) {
                Assert.That(Body, Is.Not.Null);
                Lifecycle.Add("Activate");
            }

            protected override void DeactivateInternal() {
                Assert.That(Body, Is.Not.Null);
                Lifecycle.Add("Deactivate");
            }

            protected override void DetachInternal() {
                Assert.That(Body, Is.Not.Null);
                Assert.That(IsActive, Is.False);
                Lifecycle.Add("Detach");
            }

            protected override void DisposeInternal() {
                Assert.That(Body, Is.Null);
                Lifecycle.Add("Dispose");
            }

            protected override void TickInternal(float deltaTime) => _ticks.Add(("View", deltaTime));
            protected override void LateTickInternal(float deltaTime) => _ticks.Add(("Late View", deltaTime));
        }

        private sealed class TestPresenter : IActorPresenter {
            public float DeltaTime { get; private set; }
            public float LateDeltaTime { get; private set; }

            public void Activate() { }
            public void Deactivate() { }
            public void Dispose() { }
            public void Tick(float deltaTime) => DeltaTime = deltaTime;
            public void LateTick(float deltaTime) => LateDeltaTime = deltaTime;
        }

        /// <summary>
        /// 各フェーズの実行順、時間、Bodyを再利用する際の更新を検証する
        /// </summary>
        [Test]
        public void ActorBodyPhases_AreIndependentAndSurviveActorReplacement() {
            using var body = new ActorBody(new GameObject("Body"));
            using var manager = new ActorManager<int>();
            var ticks = new List<(string, float)>();
            body.AddBodyComponent(new TestActorBodyComponent(ticks));
            body.LayeredTime.LocalTimeScale = 2.0f;
            var deltaTime = body.LayeredTime.DeltaTime;

            var actor = manager.CreateActor(1);
            var presenter = new TestPresenter();
            var view = new TestView(ticks);
            actor.SetPresenter(presenter);
            actor.SetActive(true);
            Assert.Throws<InvalidOperationException>(() => actor.SetView(view));

            manager.TickPresenter(0.25f);
            manager.LateTickPresenter(0.5f);
            Assert.That(presenter.DeltaTime, Is.EqualTo(0.25f));
            Assert.That(presenter.LateDeltaTime, Is.EqualTo(0.5f));
            Assert.That(ticks, Is.Empty);

            actor.SetBody(body);
            var anotherActor = manager.CreateActor(3);
            Assert.Throws<InvalidOperationException>(() => anotherActor.SetBody(body));
            Assert.That(anotherActor.Body, Is.Null);
            manager.DeleteActor(3);

            manager.TickBody();
            Assert.That(ticks, Is.EqualTo(new[] { ("Body", deltaTime) }));
            manager.LateTickBody();
            Assert.That(ticks, Is.EqualTo(new[] { ("Body", deltaTime), ("Late Body", deltaTime) }));

            ticks.Clear();
            actor.SetView(view);
            Assert.That(view.Body, Is.SameAs(body));
            Assert.That(view.Lifecycle, Is.EqualTo(new[] { "Attach", "Activate" }));
            Assert.Throws<InvalidOperationException>(() => actor.SetBody(null));

            manager.TickBody();
            manager.TickView();
            manager.LateTickView();
            manager.LateTickBody();
            Assert.That(ticks, Is.EqualTo(new[] {
                ("Body", deltaTime), ("Component", deltaTime), ("View", deltaTime),
                ("Late Component", deltaTime), ("Late View", deltaTime), ("Late Body", deltaTime),
            }));

            ticks.Clear();
            actor.SetActive(false);
            manager.TickBody();
            manager.LateTickBody();
            Assert.That(ticks, Is.Empty);
            actor.SetActive(true);
            body.SetActive(false);
            manager.TickBody();
            manager.TickView();
            manager.LateTickView();
            manager.LateTickBody();
            Assert.That(ticks, Is.Empty);
            body.SetActive(true);

            actor.SetView(null, prevDispose: false);
            Assert.That(view.Body, Is.Null);
            Assert.That(view.Lifecycle, Is.EqualTo(new[] { "Attach", "Activate", "Deactivate", "Activate", "Deactivate", "Detach" }));
            manager.TickView();
            manager.LateTickView();
            Assert.That(ticks, Is.Empty);
            manager.TickBody();
            manager.LateTickBody();
            Assert.That(ticks, Is.EqualTo(new[] { ("Body", deltaTime), ("Late Body", deltaTime) }));

            ticks.Clear();
            actor.SetView(view);
            manager.DeleteActor(1);
            Assert.That(actor.Body, Is.Null);
            Assert.That(view.Body, Is.Null);
            Assert.That(view.Lifecycle.GetRange(view.Lifecycle.Count - 3, 3), Is.EqualTo(new[] { "Deactivate", "Detach", "Dispose" }));
            Assert.That(body.IsActive, Is.True);

            var replacement = manager.CreateActor(2);
            Assert.That(replacement.Body, Is.Null);
            replacement.SetBody(body);
            replacement.SetView(new TestView(ticks));
            replacement.SetActive(true);
            manager.TickBody();
            manager.TickView();
            manager.LateTickView();
            manager.LateTickBody();
            Assert.That(ticks, Is.EqualTo(new[] {
                ("Body", deltaTime), ("Component", deltaTime), ("View", deltaTime),
                ("Late Component", deltaTime), ("Late View", deltaTime), ("Late Body", deltaTime),
            }));

            manager.Dispose();
            Assert.That(replacement.Body, Is.Null);
            Assert.That(body.IsActive, Is.True);
        }

        /// <summary>
        /// ActorBodyが自動更新されず、GameObjectの破棄に連動して解放されることを検証する
        /// </summary>
        [UnityTest]
        public IEnumerator ActorBody_WaitsForManagerTicksAndDisposesWithGameObject() {
            var root = new GameObject("Body");
            using var body = new ActorBody(root);
            using var manager = new ActorManager<int>();
            var ticks = new List<(string, float)>();
            body.AddBodyComponent(new TestActorBodyComponent(ticks));
            var actor = manager.CreateActor(1);
            actor.SetBody(body);
            actor.SetView(new TestView(ticks));
            actor.SetActive(true);

            yield return null;
            Assert.That(ticks, Is.Empty);
            Object.Destroy(root);
            yield return null;
            Assert.That(body.GameObject, Is.Null);
            Assert.DoesNotThrow(() => body.SetActive(false));
            manager.TickBody();
            manager.LateTickBody();
            manager.TickView();
            manager.LateTickView();
            Assert.That(ticks, Is.Empty);
        }
    }
}
