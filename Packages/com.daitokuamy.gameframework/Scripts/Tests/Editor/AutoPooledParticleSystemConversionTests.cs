using System.Linq;
using GameFramework.VfxSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;

namespace GameFramework.Tests.Editor {
    /// <summary>
    /// 変換前の参照検査と Undo による復元を検証する
    /// </summary>
    public sealed class AutoPooledParticleSystemConversionTests {
        /// <summary>
        /// 元の配置を保って Prefab 化し、粒子階層内の参照を引き継ぐ
        /// </summary>
        [Test]
        public void Convert_PreservesPrefabReferencesAndSupportsUndo() {
            var originalSelection = Selection.objects;
            var placement = new GameObject("Original Particle Placement");
            var binding = new GameObject("Timeline Binding");
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/VfxConversionTest.prefab");
            try {
                placement.transform.position = new Vector3(5.0f, 4.0f, 3.0f);
                var source = placement.AddComponent<ParticleSystem>();
                var child = new GameObject("Simulation Space");
                child.transform.SetParent(placement.transform, false);
                var main = source.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Custom;
                main.customSimulationSpace = child.transform;
                main.playOnAwake = false;
                var director = binding.AddComponent<PlayableDirector>();
                director.SetReferenceValue(new PropertyName("Particle"), source);

                var references = AutoPooledParticleSystemConversionWindow.FindReferences(source);
                Assert.That(references.Any(reference => reference.Source == director && reference.Target == source), Is.True);
                Assert.That(AutoPooledParticleSystemConversionWindow.TryConvert(source, path), Is.True);

                var player = placement.GetComponent<AutoPooledParticleSystem>();
                Assert.That(player, Is.Not.Null);
                Assert.That(player.PlayOnEnable, Is.False);
                Assert.That(placement.GetComponent<ParticleSystem>(), Is.Null);
                Assert.That(placement.GetComponent<ParticleSystemRenderer>(), Is.Null);
                Assert.That(placement.transform.position, Is.EqualTo(new Vector3(5.0f, 4.0f, 3.0f)));
                Assert.That(child.transform.parent, Is.SameAs(placement.transform));
                Assert.That(player.Prefab.main.customSimulationSpace, Is.SameAs(player.Prefab.transform.GetChild(0)));

                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.That(placement.GetComponent<AutoPooledParticleSystem>(), Is.Null);
                Assert.That(placement.GetComponent<ParticleSystem>(), Is.Not.Null);
                Assert.That(placement.GetComponent<ParticleSystemRenderer>(), Is.Not.Null);
            }
            finally {
                Selection.objects = originalSelection;
                Object.DestroyImmediate(binding);
                Object.DestroyImmediate(placement);
                AssetDatabase.DeleteAsset(path);
            }
        }
    }
}
