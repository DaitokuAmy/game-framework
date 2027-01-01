using GameFramework.TweenSystem;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameFramework.Tests.Editor {
    /// <summary>
    /// RotateByTweenerの回転を検証するテスト
    /// </summary>
    public sealed class RotateByTweenerTests {
        private GameObject _target;

        [TearDown]
        public void TearDown() {
            if (_target != null) {
                Object.DestroyImmediate(_target);
            }
        }

        [Test]
        public void RotateByTweener_RestartLoop_InterpolatesFullRotation() {
            using var tweenPlayer = new TweenPlayer();
            _target = new GameObject("RotateByLoop");

            var tween = tweenPlayer.RotateBy(_target.transform, Vector3.forward, 360.0f, 1.0f)
                .SetLoops();
            tweenPlayer.Play(tween);

            tweenPlayer.Tick(0.25f);

            AssertRotation(_target.transform.localRotation, Quaternion.AngleAxis(90.0f, Vector3.forward));

            tweenPlayer.Tick(1.0f);

            AssertRotation(_target.transform.localRotation, Quaternion.AngleAxis(90.0f, Vector3.forward));
        }

        [Test]
        public void RotateByTweener_WorldSpace_RotatesAroundWorldAxis() {
            using var tweenPlayer = new TweenPlayer();
            _target = new GameObject("RotateByWorld");
            var initialRotation = Quaternion.Euler(30.0f, 0.0f, 0.0f);
            _target.transform.rotation = initialRotation;

            var tween = tweenPlayer.RotateBy(_target.transform, Vector3.up, 90.0f, 1.0f, Space.World);
            tweenPlayer.Play(tween);

            tweenPlayer.Tick(0.5f);

            var expected = Quaternion.AngleAxis(45.0f, Vector3.up) * initialRotation;
            AssertRotation(_target.transform.rotation, expected);
        }

        private void AssertRotation(Quaternion actual, Quaternion expected) {
            Assert.That(Quaternion.Angle(actual, expected), Is.LessThan(0.001f));
        }
    }
}
