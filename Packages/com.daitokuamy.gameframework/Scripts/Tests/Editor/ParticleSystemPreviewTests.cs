using System.Collections;
using System.Linq;
using GameFramework.VfxSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GameFramework.Tests.Editor {
    /// <summary>
    /// 選択中のプレビューの配置と解放を検証する
    /// </summary>
    public sealed class ParticleSystemPreviewTests {
        /// <summary>
        /// 一時インスタンスを元のシーンに保存せず配置し、選択解除で破棄する
        /// </summary>
        [UnityTest]
        public IEnumerator Preview_DoesNotSaveInstanceAndClearsItOnSelectionChange() {
            var originalSelection = Selection.objects;
            var prefabPath = AssetDatabase.GenerateUniqueAssetPath("Assets/VfxPreviewTest.prefab");
            var scene = EditorSceneManager.NewPreviewScene();
            var placement = new GameObject("Preview Placement");
            try {
                var template = new GameObject("Preview Particle Test");
                SceneManager.MoveGameObjectToScene(template, scene);
                template.AddComponent<ParticleSystem>();
                var prefab = PrefabUtility.SaveAsPrefabAsset(template, prefabPath);
                Object.DestroyImmediate(template);

                placement.transform.position = new Vector3(5.0f, 4.0f, 3.0f);
                var player = placement.AddComponent<AutoPooledParticleSystem>();
                using (var serialized = new SerializedObject(player)) {
                    serialized.FindProperty("_prefab").objectReferenceValue = prefab.GetComponent<ParticleSystem>();
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                Selection.activeGameObject = placement;
                Assert.That(Selection.activeGameObject, Is.SameAs(placement));
                Assert.That(ParticleSystemPreviewOverlay.EnsureInstance(player), Is.True);
                var preview = Resources.FindObjectsOfTypeAll<ParticleSystem>().Single(particle =>
                    particle.name == $"{prefab.name}(Clone)" && particle.gameObject.hideFlags == HideFlags.HideAndDontSave);
                Assert.That(preview.transform.position, Is.EqualTo(placement.transform.position));
                Assert.That(preview.gameObject.scene, Is.EqualTo(placement.scene));

                Selection.activeObject = null;
                for (var i = 0; i < 5 && preview != null; i++) {
                    yield return null;
                }

                Assert.That(preview == null, Is.True);
            }
            finally {
                Selection.objects = originalSelection;
                Object.DestroyImmediate(placement);
                EditorSceneManager.ClosePreviewScene(scene);
                AssetDatabase.DeleteAsset(prefabPath);
            }
        }
    }
}
