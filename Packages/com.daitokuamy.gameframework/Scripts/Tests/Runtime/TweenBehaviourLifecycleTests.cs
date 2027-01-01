using System.Collections;
using GameFramework.TweenSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameFramework.Tests.Runtime {
    /// <summary>
    /// TweenBehaviourの有効化と無効化を検証
    /// </summary>
    public sealed class TweenBehaviourLifecycleTests {
        [UnityTest]
        public IEnumerator ScaleTween_ShouldPlayOnEnableAndRestoreOnDisable() {
            var target = new GameObject("Scale Tween");
            target.SetActive(false);
            target.transform.localScale = Vector3.one * 2.0f;
            var behaviour = target.AddComponent<ScaleTweenBehaviour>();

            try {
                target.SetActive(true);
                Assert.That(behaviour.IsPlaying, Is.True);
                yield return null;
                yield return null;
                Assert.That(target.transform.localScale.x, Is.GreaterThan(2.0f));

                target.SetActive(false);
                Assert.That(behaviour.IsPlaying, Is.False);
                Assert.That(target.transform.localScale, Is.EqualTo(Vector3.one * 2.0f));
            } finally {
                Object.Destroy(target);
            }
        }
    }
}
