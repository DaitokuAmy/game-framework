using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace GameFramework.VfxSystem {
    /// <summary>
    /// 配置済みの ParticleSystem を Prefab と Player に変換する
    /// </summary>
    internal sealed class AutoPooledParticleSystemConversionWindow : EditorWindow {
        /// <summary>変換コマンドのメニューパス</summary>
        private const string MenuPath = "GameObject/Game Framework/Convert to Auto Pooled Particle System";

        /// <summary>
        /// 外部から削除予定コンポーネントを参照している箇所
        /// </summary>
        internal readonly struct Reference {
            /// <summary>参照元コンポーネント</summary>
            public Component Source { get; }
            /// <summary>フィールドのパスまたはトラック名</summary>
            public string Property { get; }
            /// <summary>参照先コンポーネント</summary>
            public Object Target { get; }

            /// <summary>
            /// 変換で失われる参照を記録する
            /// </summary>
            /// <param name="source">参照元コンポーネント</param>
            /// <param name="property">フィールドのパスまたはトラック名</param>
            /// <param name="target">参照先コンポーネント</param>
            public Reference(Component source, string property, Object target) {
                Source = source;
                Property = property;
                Target = target;
            }
        }

        private ParticleSystem _source;
        private List<Reference> _references;
        private Vector2 _scroll;

        /// <summary>
        /// 読み込み済みシーンと Prefab Stage から削除対象への参照を集める
        /// </summary>
        /// <param name="source">変換元の ParticleSystem</param>
        internal static List<Reference> FindReferences(ParticleSystem source) {
            var removed = new HashSet<Component>(source.GetComponentsInChildren<ParticleSystem>(true));
            removed.UnionWith(source.GetComponentsInChildren<ParticleSystemRenderer>(true));
            var particleObjects = new HashSet<GameObject>();
            foreach (var component in removed) {
                particleObjects.Add(component.gameObject);
            }

            var scenes = new HashSet<Scene>();
            for (var i = 0; i < SceneManager.sceneCount; i++) {
                scenes.Add(SceneManager.GetSceneAt(i));
            }

            scenes.Add(source.gameObject.scene);
            var references = new List<Reference>();
            foreach (var scene in scenes) {
                if (!scene.isLoaded) {
                    continue;
                }

                foreach (var root in scene.GetRootGameObjects()) {
                    foreach (var component in root.GetComponentsInChildren<Component>(true)) {
                        if (component != null && component is not Transform && !removed.Contains(component)) {
                            CollectReferences(component, removed, particleObjects, references);
                        }
                    }
                }
            }

            return references;
        }

        /// <summary>
        /// 見た目の Prefab を作成し、元の Transform を残して Player へ置換する
        /// </summary>
        /// <param name="source">変換元の ParticleSystem</param>
        /// <param name="path">新規 Prefab の保存先</param>
        internal static bool TryConvert(ParticleSystem source, string path) {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject prefab;
            try {
                var parameters = new InstantiateParameters { scene = scene };
                var clone = Object.Instantiate(source.gameObject, parameters);
                clone.name = source.name;
                clone.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                clone.transform.localScale = Vector3.one;
                clone.SetActive(true);
                prefab = PrefabUtility.SaveAsPrefabAsset(clone, path);
            }
            finally {
                EditorSceneManager.ClosePreviewScene(scene);
            }

            if (prefab == null) {
                return false;
            }

            var root = source.gameObject;
            var playOnEnable = source.main.playOnAwake;
            var particleSystems = root.GetComponentsInChildren<ParticleSystem>(true);
            var renderers = root.GetComponentsInChildren<ParticleSystemRenderer>(true);
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Convert to Auto Pooled Particle System");
            var player = Undo.AddComponent<AutoPooledParticleSystem>(root);
            if (player == null) {
                AssetDatabase.DeleteAsset(path);
                return false;
            }

            Undo.RecordObject(player, "Assign ParticleSystem Prefab");
            player.SetConvertedPrefab(prefab.GetComponent<ParticleSystem>(), playOnEnable);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);

            foreach (var renderer in renderers) {
                Undo.DestroyObjectImmediate(renderer);
            }

            for (var i = particleSystems.Length - 1; i >= 0; i--) {
                Undo.DestroyObjectImmediate(particleSystems[i]);
            }

            if (particleSystems.Any(particle => particle != null) || renderers.Any(renderer => renderer != null)) {
                Undo.RevertAllDownToGroup(undoGroup);
                AssetDatabase.DeleteAsset(path);
                EditorUtility.DisplayDialog("Convert Particle System",
                    "This prefab does not allow the particle components to be removed.", "OK");
                return false;
            }

            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = root;
            return true;
        }

        /// <summary>
        /// 選択中の配置を検査して変換ダイアログを開く
        /// </summary>
        [MenuItem(MenuPath, false, 30)]
        private static void Open() {
            var source = Selection.activeGameObject.GetComponent<ParticleSystem>();
            if (!ValidateHierarchy(source)) {
                return;
            }

            var window = CreateInstance<AutoPooledParticleSystemConversionWindow>();
            window.titleContent = new GUIContent("Convert Particle System");
            window.minSize = new Vector2(420.0f, 200.0f);
            window._source = source;
            window._references = FindReferences(source);
            window.ShowUtility();
        }

        /// <summary>
        /// 編集中の ParticleSystem を単一選択しているかを調べる
        /// </summary>
        [MenuItem(MenuPath, true)]
        private static bool CanOpen() {
            var selected = Selection.activeGameObject;
            return !EditorApplication.isPlayingOrWillChangePlaymode && selected != null && Selection.count == 1 &&
                !EditorUtility.IsPersistent(selected) && selected.GetComponent<ParticleSystem>() != null;
        }

        /// <summary>
        /// 変換の概要と削除対象への既存参照を表示する
        /// </summary>
        private void OnGUI() {
            if (_source == null || EditorApplication.isPlayingOrWillChangePlaymode) {
                Close();
                return;
            }

            EditorGUILayout.LabelField(_source.name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Create a particle prefab and replace the particle components with an Auto Pooled Particle System.",
                EditorStyles.wordWrappedLabel);
            if (_references.Count != 0) {
                EditorGUILayout.HelpBox("Review these references before removing the original particle components.", MessageType.Warning);
            }

            using (var scroll = new EditorGUILayout.ScrollViewScope(_scroll)) {
                _scroll = scroll.scrollPosition;
                foreach (var reference in _references) {
                    if (reference.Source == null || reference.Target == null) {
                        continue;
                    }

                    using (new EditorGUILayout.HorizontalScope()) {
                        EditorGUILayout.LabelField($"{reference.Source.name} · {reference.Property} → {reference.Target.name}");
                        if (GUILayout.Button("Select", GUILayout.Width(60.0f))) {
                            Selection.activeGameObject = reference.Source.gameObject;
                            EditorGUIUtility.PingObject(reference.Source);
                        }
                    }
                }
            }

            EditorGUILayout.LabelField("Checks loaded scenes, the open Prefab Stage and Timeline bindings. " +
                "Runtime lookups and unopened scenes require a separate check.", EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope()) {
                if (GUILayout.Button("Cancel")) {
                    Close();
                }

                var label = _references.Count == 0 ? "Convert" : "Convert Anyway";
                if (GUILayout.Button(label)) {
                    ConfirmConversion();
                }
            }
        }

        /// <summary>
        /// 保存先を選び、最新の参照結果を確認してから変換する
        /// </summary>
        private void ConfirmConversion() {
            if (!ValidateHierarchy(_source)) {
                return;
            }

            var references = FindReferences(_source);
            if (!_references.SequenceEqual(references)) {
                _references = references;
                return;
            }

            var path = EditorUtility.SaveFilePanelInProject(
                "Save ParticleSystem Prefab", $"{_source.name} Particles", "prefab", "Choose a new prefab asset path.");
            if (string.IsNullOrEmpty(path)) {
                return;
            }

            if (AssetDatabase.LoadMainAssetAtPath(path) != null) {
                EditorUtility.DisplayDialog("Convert Particle System", "Choose a path for a new prefab.", "OK");
                return;
            }

            if (TryConvert(_source, path)) {
                Close();
            }
        }

        /// <summary>
        /// Prefab にコピーできる粒子専用の階層かを確認する
        /// </summary>
        /// <param name="source">変換元の ParticleSystem</param>
        private static bool ValidateHierarchy(ParticleSystem source) {
            if (!ParticleSystemInstance.HasSupportedComponents(source.gameObject)) {
                EditorUtility.DisplayDialog("Convert Particle System",
                    "Select a particle hierarchy containing only transforms and particle components.", "OK");
                return false;
            }

            foreach (var particle in source.GetComponentsInChildren<ParticleSystem>(true)) {
                using var serialized = new SerializedObject(particle);
                var property = serialized.GetIterator();
                while (property.Next(true)) {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) {
                        continue;
                    }

                    var target = property.objectReferenceValue;
                    var targetTransform = target switch {
                        Component component => component.transform,
                        GameObject gameObject => gameObject.transform,
                        _ => null,
                    };
                    if (targetTransform != null && !EditorUtility.IsPersistent(target) &&
                        !targetTransform.IsChildOf(source.transform)) {
                        EditorUtility.DisplayDialog("Convert Particle System",
                            $"The prefab cannot preserve the scene reference {particle.name}.{property.propertyPath}.", "OK");
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// コンポーネントのシリアライズ済み参照と Timeline のバインディングを確認する
        /// </summary>
        /// <param name="source">参照元コンポーネント</param>
        /// <param name="removed">削除対象コンポーネント</param>
        /// <param name="particleObjects">粒子コンポーネントが取り除かれる GameObject</param>
        /// <param name="references">検出した参照の追加先</param>
        private static void CollectReferences(Component source, HashSet<Component> removed,
            HashSet<GameObject> particleObjects, List<Reference> references) {
            if (source is PlayableDirector director && director.playableAsset != null) {
                foreach (var output in director.playableAsset.outputs) {
                    if (output.sourceObject == null) {
                        continue;
                    }

                    var target = director.GetGenericBinding(output.sourceObject);
                    if (target is Component component && removed.Contains(component) ||
                        target is GameObject gameObject && particleObjects.Contains(gameObject)) {
                        references.Add(new Reference(source, output.streamName, target));
                    }
                }
            }

            using var serialized = new SerializedObject(source);
            var property = serialized.GetIterator();
            var visited = new HashSet<long>();
            var enterChildren = true;
            while (property.Next(enterChildren)) {
                enterChildren = property.propertyPath != "m_SceneBindings" || source is not PlayableDirector;
                if (!enterChildren) {
                    continue;
                }

                if (property.propertyType == SerializedPropertyType.ManagedReference) {
                    enterChildren = visited.Add(property.managedReferenceId);
                }

                if (property.propertyType != SerializedPropertyType.ObjectReference) {
                    continue;
                }

                var target = property.objectReferenceValue;
                if (target is Component component && removed.Contains(component) ||
                    source is PlayableDirector && target is GameObject gameObject && particleObjects.Contains(gameObject)) {
                    references.Add(new Reference(source, property.propertyPath, target));
                }
            }
        }

    }
}
