using System.Reflection;
using GameFramework.ProjectileSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SampleGame.Tests {
    /// <summary>
    /// 既存のビーム素材で照射中の追従と停止を検証する
    /// </summary>
    public sealed class BeamProjectileTests {
        private sealed class Controller : IBeamProjectileController {
            /// <inheritdoc/>
            public Vector3 HeadPosition { get; set; }
            /// <inheritdoc/>
            public Vector3 TailPosition { get; set; }
            /// <inheritdoc/>
            public Quaternion Rotation => Quaternion.LookRotation(HeadPosition - TailPosition);
            /// <inheritdoc/>
            public float Distance => Vector3.Distance(HeadPosition, TailPosition);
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
        [Test]
        public void HeldBeamTracksAimAndStops() {
            const string path = "Assets/SampleGameAssets/Projectile/Beam/lazer/lazer001/Prefabs/pfb_prj_beam_lazer001.prefab";
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var beam = instance.GetComponent<IBeamProjectile>();
            var body = instance.transform.Find("pfb_ps_wld_lazer001_body");
            Assert.That(body, Is.Not.Null);
            Assert.That(body.GetComponentsInChildren<MeshRenderer>(), Is.Empty);
            var shaft = instance.transform.Find("Shaft");
            Assert.That(shaft, Is.Not.Null);
            var bodyScale = body.localScale;
            var head = instance.transform.Find("pfb_ps_wld_lazer001_head");
            var contact = instance.transform.Find("pfb_ps_wld_lazer001_contact");
            var muzzle = instance.transform.Find("pfb_ps_wld_lazer001_muzzle");
            Assert.That(head, Is.Not.Null);
            Assert.That(contact, Is.Not.Null);
            Assert.That(muzzle, Is.Not.Null);
            var controller = new Controller { HeadPosition = Vector3.forward };
            beam.SetActive(true);
            typeof(BeamProjectile).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(beam, null);
            beam.Play(controller);
            for (var frame = 0; frame < 60; frame++) {
                controller.HeadPosition = new Vector3(frame * 0.1f, 0, 5);
                controller.TailPosition = new Vector3(0, frame * 0.02f, 0);
                controller.IsHitting = frame >= 20 && frame < 40;
                beam.Tick(1f / 60);
                Assert.That(beam.IsPlaying, Is.True);
                Assert.That(instance.transform.position, Is.EqualTo(controller.HeadPosition));
                Assert.That(Vector3.Distance(shaft.TransformPoint(Vector3.back), controller.TailPosition), Is.LessThan(0.001f));
                Assert.That(body.localScale, Is.EqualTo(bodyScale));
                Assert.That(Vector3.Distance(head.position, controller.HeadPosition), Is.LessThan(0.001f));
                Assert.That(Vector3.Distance(contact.position, controller.HeadPosition), Is.LessThan(0.001f));
                Assert.That(Vector3.Distance(muzzle.position, controller.TailPosition), Is.LessThan(0.001f));
            }
            beam.StopImmediate();
            beam.SetActive(false);
            Assert.That(beam.IsPlaying, Is.False);
            Assert.That(instance.activeInHierarchy, Is.False);
            instance.GetComponent<IBeamProjectileComponent>().Dispose();
            Object.DestroyImmediate(instance);
        }

        /// <summary>
        /// 標準ビームが敵と地形のうち手前で止まり、射程外へ接触しないことを確認する
        /// </summary>
        [Test]
        public void StandardBeamUsesNearestColliderWithinRange() {
            const string enemyPath = "Assets/SampleGameAssets/Actor/Enemy/0001/Prefabs/pfb_act_enm_0001_00.prefab";
            var origin = new GameObject("Beam test origin");
            var enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(enemyPath));
            var wall = new GameObject("Beam test wall");
            try {
                origin.transform.position = new Vector3(1000.0f, 1000.0f, 1000.0f);
                enemy.transform.position = origin.transform.position + Vector3.forward * 8.0f;
                wall.transform.position = origin.transform.position + Vector3.forward * 5.0f;
                wall.AddComponent<BoxCollider>();
                Physics.SyncTransforms();

                var mask = LayerMask.GetMask("Default", "BeamTarget");
                IBeamProjectileController controller = new ParticleBeamProjectileController(
                    origin.transform, Vector3.zero, Quaternion.identity, 1000.0f, 1000.0f, mask, 0.0f, 10.0f, 0.0f);
                controller.Play();
                controller.Tick(0.02f);
                Assert.That(controller.IsHitting, Is.True);
                Assert.That(controller.Distance, Is.EqualTo(4.5f).Within(0.001f));

                wall.SetActive(false);
                Physics.SyncTransforms();
                controller.Tick(0.02f);
                Assert.That(controller.IsHitting, Is.True);
                Assert.That(controller.Distance, Is.EqualTo(7.15f).Within(0.001f));

                enemy.transform.position = origin.transform.position + Vector3.forward * 15.0f;
                Physics.SyncTransforms();
                controller.Tick(0.02f);
                Assert.That(controller.IsHitting, Is.False);
                Assert.That(controller.Distance, Is.EqualTo(10.0f).Within(0.001f));
            }
            finally {
                Object.DestroyImmediate(wall);
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(origin);
            }
        }
    }
}
