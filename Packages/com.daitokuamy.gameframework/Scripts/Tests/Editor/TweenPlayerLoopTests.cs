using System;
using GameFramework.TweenSystem;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameFramework.Tests.Editor {
    /// <summary>
    /// TweenPlayer の loop 再生を検証するテスト
    /// </summary>
    public sealed class TweenPlayerLoopTests {
        private readonly System.Collections.Generic.List<GameObject> _createdGameObjects = new();

        [TearDown]
        public void TearDown() {
            for (var i = _createdGameObjects.Count - 1; i >= 0; i--) {
                if (_createdGameObjects[i] != null) {
                    Object.DestroyImmediate(_createdGameObjects[i]);
                }
            }

            _createdGameObjects.Clear();
        }

        [Test]
        public void ScaleTweener_SetLoops_RestartLoopConsumesOverflowTime() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("ScaleLoop");
            target.transform.localScale = Vector3.one;

            var handle = tweenPlayer.Play(
                tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f)
                    .SetLoops(2));

            tweenPlayer.Tick(1.25f);

            Assert.That(handle.IsCompleted, Is.False);
            AssertScale(target.transform.localScale, 1.25f);

            tweenPlayer.Tick(0.75f);

            Assert.That(handle.IsCompleted, Is.True);
            AssertScale(target.transform.localScale, 2.0f);
        }

        [Test]
        public void ScaleTweener_SetLoops_YoyoLoopConsumesOverflowTime() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("ScaleYoyoLoop");
            target.transform.localScale = Vector3.one;

            var handle = tweenPlayer.Play(
                tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f)
                    .SetLoops(2, LoopType.Yoyo));

            tweenPlayer.Tick(1.25f);

            Assert.That(handle.IsCompleted, Is.False);
            AssertScale(target.transform.localScale, 1.75f);

            tweenPlayer.Tick(0.75f);

            Assert.That(handle.IsCompleted, Is.True);
            AssertScale(target.transform.localScale, 1.0f);
        }

        [Test]
        public void ScaleTweener_SetLoopInterval_WaitsAtEndBeforeRestart() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("ScaleLoopInterval");
            target.transform.localScale = Vector3.one;

            var handle = tweenPlayer.Play(
                tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f)
                    .SetLoops(2)
                    .SetLoopInterval(0.5f));

            tweenPlayer.Tick(1.25f);

            Assert.That(handle.IsCompleted, Is.False);
            AssertScale(target.transform.localScale, 2.0f);

            tweenPlayer.Tick(0.5f);

            AssertScale(target.transform.localScale, 1.25f);
        }

        [Test]
        public void ScaleTweener_SetLoopInterval_YoyoWaitsAtTurnaround() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("ScaleYoyoLoopInterval");
            target.transform.localScale = Vector3.one;

            tweenPlayer.Play(
                tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f)
                    .SetLoops(2, LoopType.Yoyo)
                    .SetLoopInterval(0.5f));

            tweenPlayer.Tick(1.25f);

            AssertScale(target.transform.localScale, 2.0f);

            tweenPlayer.Tick(0.5f);

            AssertScale(target.transform.localScale, 1.75f);
        }

        [Test]
        public void ScaleTweener_ForceComplete_YoyoEvenLoopFinishesAtStartValue() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("ScaleYoyoForceComplete");
            target.transform.localScale = Vector3.one;

            var handle = tweenPlayer.Play(
                tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f)
                    .SetLoops(2, LoopType.Yoyo));

            tweenPlayer.Tick(0.25f);
            handle.ForceComplete();

            Assert.That(handle.IsCompleted, Is.True);
            AssertScale(target.transform.localScale, 1.0f);
        }

        [Test]
        public void Sequence_SetLoops_RestartLoopReplaysTimeline() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("SequenceLoop");
            target.transform.localScale = Vector3.one;

            var sequence = tweenPlayer.CreateSequence()
                .Append(tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f))
                .Append(tweenPlayer.ScaleTo(target.transform, Vector3.one * 3.0f, 1.0f))
                .SetLoops(2);

            var handle = tweenPlayer.Play(sequence);

            tweenPlayer.Tick(2.25f);

            Assert.That(handle.IsCompleted, Is.False);
            AssertScale(target.transform.localScale, 1.25f);

            tweenPlayer.Tick(1.75f);

            Assert.That(handle.IsCompleted, Is.True);
            AssertScale(target.transform.localScale, 3.0f);
        }

        [Test]
        public void Sequence_SetLoopInterval_WaitsAtEndBeforeRestart() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("SequenceLoopInterval");
            target.transform.localScale = Vector3.one;

            var sequence = tweenPlayer.CreateSequence()
                .Append(tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f))
                .SetLoops(2)
                .SetLoopInterval(0.5f);

            var handle = tweenPlayer.Play(sequence);

            tweenPlayer.Tick(1.25f);

            Assert.That(handle.IsCompleted, Is.False);
            AssertScale(target.transform.localScale, 2.0f);

            tweenPlayer.Tick(0.5f);

            AssertScale(target.transform.localScale, 1.25f);
        }

        [Test]
        public void SetLoopInterval_NegativeValue_ThrowsArgumentOutOfRangeException() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("InvalidLoopInterval");
            var tween = tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f);

            Assert.That(
                () => tween.SetLoopInterval(-0.1f),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void Sequence_SetLoops_RestartLoopResetsLoopedChildProgress() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("NestedLoopSequence");
            target.transform.localScale = Vector3.one;

            var sequence = tweenPlayer.CreateSequence()
                .Append(
                    tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f)
                        .SetLoops(3))
                .AppendInterval(1.0f)
                .SetLoops(2);

            var handle = tweenPlayer.Play(sequence);

            tweenPlayer.Tick(5.25f);

            Assert.That(handle.IsCompleted, Is.False);
            AssertScale(target.transform.localScale, 1.25f);
        }

        [Test]
        public void SetLoops_MinusOne_CancelsWithoutCompleting() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("InfiniteLoop");
            target.transform.localScale = Vector3.one;

            var handle = tweenPlayer.Play(
                tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f)
                    .SetLoops(-1));

            tweenPlayer.Tick(5.0f);

            Assert.That(handle.IsCompleted, Is.False);

            handle.Cancel();

            Assert.That(handle.IsValid, Is.False);
            Assert.That(handle.IsCompleted, Is.False);
        }

        [Test]
        public void SetLoops_WithoutCount_CreatesInfiniteLoop() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("InfiniteLoopByOverload");
            target.transform.localScale = Vector3.one;

            var handle = tweenPlayer.Play(
                tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f)
                    .SetLoops());

            tweenPlayer.Tick(5.0f);

            Assert.That(handle.IsCompleted, Is.False);

            handle.Cancel();

            Assert.That(handle.IsValid, Is.False);
            Assert.That(handle.IsCompleted, Is.False);
        }

        [Test]
        public void Sequence_DoesNotAcceptInfiniteLoopChild() {
            using var tweenPlayer = new TweenPlayer();
            var target = CreateGameObject("InfiniteChild");

            var tween = tweenPlayer.ScaleTo(target.transform, Vector3.one * 2.0f, 1.0f)
                .SetLoops(-1);

            Assert.That(
                () => tweenPlayer.CreateSequence().Append(tween),
                Throws.InvalidOperationException);
        }

        [Test]
        public void Sequence_DoesNotAcceptYoyoLoopType() {
            using var tweenPlayer = new TweenPlayer();

            Assert.That(
                () => tweenPlayer.CreateSequence().SetLoops(2, LoopType.Yoyo),
                Throws.TypeOf<System.NotSupportedException>());
        }

        private GameObject CreateGameObject(string name) {
            var gameObject = new GameObject(name);
            _createdGameObjects.Add(gameObject);
            return gameObject;
        }

        private static void AssertScale(Vector3 actual, float expected) {
            Assert.That(actual.x, Is.EqualTo(expected).Within(0.0001f));
            Assert.That(actual.y, Is.EqualTo(expected).Within(0.0001f));
            Assert.That(actual.z, Is.EqualTo(expected).Within(0.0001f));
        }
    }
}
