using System.Collections;
using GameFramework.ProjectileSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SampleGame.Tests {
    /// <summary>
    /// 既存のビーム素材で照射中の追従と停止を検証する
    /// </summary>
    public sealed class BeamProjectileTests {
        private sealed class Controller : IBeamProjectileController {
            /// <inheritdoc/>
            public Vector3 HeadPosition { get; set; }
            /// <inheritdoc/>
            public Vector3 TailPosition => Vector3.zero;
            /// <inheritdoc/>
            public Quaternion Rotation => Quaternion.LookRotation(HeadPosition);
            /// <inheritdoc/>
            public float Distance => HeadPosition.magnitude;
            /// <inheritdoc/>
            public float Thickness => 1;
            /// <inheritdoc/>
            public bool IsSolid => true;
            /// <inheritdoc/>
            public bool IsHitting { get; set; }

            /// <inheritdoc/>
            public void Play() { }

            /// <inheritdoc/>
            public bool Tick(float deltaTime) => true;

            /// <inheritdoc/>
            public void Stop(Vector3? stopPosition) { }
        }

        /// <summary>
        /// 長押し中の照準変更と接触、解除時の非表示を確認する
        /// </summary>
        [UnityTest]
        public IEnumerator HeldBeamTracksAimAndStops() {
            yield return new EnterPlayMode();
            foreach (var key in new[] { "lazer001", "lazer002" }) {
                var path = $"Assets/SampleGameAssets/Projectile/Beam/lazer/{key}/pfb_prj_beam_{key}.prefab";
                var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                var beam = instance.GetComponent<IBeamProjectile>();
                var controller = new Controller { HeadPosition = Vector3.forward };
                beam.SetActive(true);
                beam.Play(controller);
                for (var frame = 0; frame < 60; frame++) {
                    controller.HeadPosition = new Vector3(frame * 0.1f, 0, 5);
                    controller.IsHitting = frame >= 20 && frame < 40;
                    beam.Tick(1f / 60);
                    Assert.That(beam.IsPlaying, Is.True, key);
                    Assert.That(instance.transform.position, Is.EqualTo(controller.HeadPosition), key);
                    yield return null;
                }
                beam.StopImmediate();
                beam.SetActive(false);
                Assert.That(beam.IsPlaying, Is.False, key);
                Assert.That(instance.activeInHierarchy, Is.False, key);
                Object.Destroy(instance);
            }
            yield return new ExitPlayMode();
        }
    }
}
