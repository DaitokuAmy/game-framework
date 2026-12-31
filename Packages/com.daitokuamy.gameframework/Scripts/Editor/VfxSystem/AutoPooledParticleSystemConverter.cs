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
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class AutoPooledParticleSystemConverter {
        /// <summary>変換コマンドのメニューパス</summary>
        private const string MenuPath = "GameObject/Game Framework/Vfx System/Convert to Auto Pooled Particle System";
        /// <summary>逆変換コマンドのメニューパス</summary>
        private const string RestoreMenuPath = "GameObject/Game Framework/Vfx System/Convert to Particle System Prefab";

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

        private static System.Action s_pendingConversion;

        /// <summary>
        /// 読み込み済みシーンと Prefab Stage から削除対象への参照を集める
        /// </summary>
        /// <param name="source">変換元の ParticleSystem</param>
        internal static List<Reference> FindReferences(ParticleSystem source) {
            return FindReferences(new[] { source });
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

            if (TryReplace(new[] { source }, new[] { prefab.GetComponent<ParticleSystem>() }, false)) {
                return true;
            }

            AssetDatabase.DeleteAsset(path);
            return false;
        }

        /// <summary>
        /// 変換対象の配置をまとめて検査し、削除されるコンポーネントへの参照を集める
        /// </summary>
        /// <param name="sources">変換元の ParticleSystem</param>
        private static List<Reference> FindReferences(ParticleSystem[] sources) {
            var removed = new HashSet<Component>();
            foreach (var source in sources) {
                removed.UnionWith(source.GetComponentsInChildren<ParticleSystem>(true));
                removed.UnionWith(source.GetComponentsInChildren<ParticleSystemRenderer>(true));
            }

            return FindReferences(removed);
        }

        /// <summary>
        /// 削除対象コンポーネントを参照するシーン内のコンポーネントを集める
        /// </summary>
        /// <param name="removed">変換で削除されるコンポーネント</param>
        private static List<Reference> FindReferences(HashSet<Component> removed) {
            var particleObjects = new HashSet<GameObject>();
            foreach (var component in removed) {
                particleObjects.Add(component.gameObject);
            }

            var scenes = new HashSet<Scene>();
            for (var i = 0; i < SceneManager.sceneCount; i++) {
                scenes.Add(SceneManager.GetSceneAt(i));
            }

            foreach (var gameObject in particleObjects) {
                scenes.Add(gameObject.scene);
            }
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
        /// 元の GameObject と Transform を残し、選択した配置を一括で Player に置き換える
        /// </summary>
        /// <param name="sources">変換元の配置</param>
        /// <param name="prefabs">各配置が参照する再生用 Prefab</param>
        /// <param name="unpack">既存 Prefab のインスタンスを展開する場合は true</param>
        private static bool TryReplace(ParticleSystem[] sources, ParticleSystem[] prefabs, bool unpack) {
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Convert to Auto Pooled Particle System");
            var roots = new GameObject[sources.Length];
            for (var i = 0; i < sources.Length; i++) {
                var root = sources[i].gameObject;
                roots[i] = root;
                if (unpack) {
                    PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.UserAction);
                }

                if (!ReplaceParticleComponents(root, prefabs[i])) {
                    Undo.RevertAllDownToGroup(undoGroup);
                    EditorUtility.DisplayDialog("Convert Particle System",
                        "This prefab does not allow the particle components to be removed.", "OK");
                    return false;
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            Selection.objects = roots;
            return true;
        }

        /// <summary>
        /// 配置の粒子コンポーネントを指定された Prefab を再生する Player に置き換える
        /// </summary>
        /// <param name="root">変換元の GameObject</param>
        /// <param name="prefab">再生用 Prefab のルート</param>
        private static bool ReplaceParticleComponents(GameObject root, ParticleSystem prefab) {
            var particleSystems = root.GetComponentsInChildren<ParticleSystem>(true);
            var renderers = root.GetComponentsInChildren<ParticleSystemRenderer>(true);
            var player = Undo.AddComponent<AutoPooledParticleSystem>(root);
            if (player == null) {
                return false;
            }

            Undo.RecordObject(player, "Assign ParticleSystem Prefab");
            player.SetConvertedPrefab(prefab);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);

            foreach (var renderer in renderers) {
                Undo.DestroyObjectImmediate(renderer);
            }

            for (var i = particleSystems.Length - 1; i >= 0; i--) {
                Undo.DestroyObjectImmediate(particleSystems[i]);
            }

            return particleSystems.All(particle => particle == null) && renderers.All(renderer => renderer == null);
        }

        /// <summary>
        /// 選択中の配置を検査し、必要な確認を経て変換する
        /// </summary>
        [MenuItem(MenuPath, false, 10)]
        private static void Open() {
            QueueConversion(ConvertSelectedPlacements);
        }

        /// <summary>
        /// 選択階層から ParticleSystem の配置を Player に変換する
        /// </summary>
        private static void ConvertSelectedPlacements() {
            var sources = GetSelectedPlacements<ParticleSystem>();
            if (sources.Length == 0) {
                SceneView.lastActiveSceneView?.ShowNotification(new GUIContent("No ParticleSystem placements to convert."));
                return;
            }

            if (!sources.All(ValidateHierarchy) || !CanConvertTogether(sources)) {
                return;
            }

            if (ConfirmReferenceChanges("Convert to Auto Pooled Particle System", FindReferences(sources))) {
                ConvertSelection(sources);
            }
        }

        /// <summary>
        /// 選択階層に変換または逆変換の対象があるとき、両方のメニューを表示する
        /// </summary>
        [MenuItem(MenuPath, true)]
        [MenuItem(RestoreMenuPath, true)]
        private static bool CanOpen() {
            return !EditorApplication.isPlayingOrWillChangePlaymode &&
                (GetSelectedPlacements<ParticleSystem>().Length != 0 ||
                 GetSelectedPlacements<AutoPooledParticleSystem>().Length != 0);
        }

        /// <summary>
        /// Player の再生用 Prefab を通常の Prefab インスタンスとして配置し直す
        /// </summary>
        [MenuItem(RestoreMenuPath, false, 10)]
        private static void RestoreSelection() {
            QueueConversion(RestoreSelectedPlacements);
        }

        /// <summary>
        /// 選択階層から Player を ParticleSystem Prefab の配置に戻す
        /// </summary>
        private static void RestoreSelectedPlacements() {
            var players = GetSelectedPlacements<AutoPooledParticleSystem>();
            if (players.Length == 0) {
                SceneView.lastActiveSceneView?.ShowNotification(new GUIContent("No Auto Pooled Particle Systems to convert."));
                return;
            }

            if (!players.All(CanRestore)) {
                EditorUtility.DisplayDialog("Convert to Particle System Prefab",
                    "Each Player must reference a ParticleSystem prefab root and be on a standalone GameObject or an outermost prefab instance root.", "OK");
                return;
            }

            if (ConfirmReferenceChanges("Convert to Particle System Prefab", FindReferences(new HashSet<Component>(players)))) {
                TryRestore(players);
            }
        }

        /// <summary>
        /// 複数選択に対するメニュー呼び出しを集約し、選択全体を一度だけ処理する
        /// </summary>
        /// <param name="conversion">選択全体に実行する変換</param>
        private static void QueueConversion(System.Action conversion) {
            if (s_pendingConversion != null) {
                return;
            }

            s_pendingConversion = conversion;
            EditorApplication.update += RunQueuedConversion;
        }

        /// <summary>
        /// メニューの処理が終わってから変換を実行する
        /// </summary>
        private static void RunQueuedConversion() {
            EditorApplication.update -= RunQueuedConversion;
            try {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) {
                    s_pendingConversion?.Invoke();
                }
            }
            finally {
                s_pendingConversion = null;
            }
        }

        /// <summary>
        /// Player の配置と Prefab 参照を逆変換に使えるかを調べる
        /// </summary>
        /// <param name="player">変換元の配置</param>
        private static bool CanRestore(AutoPooledParticleSystem player) {
            var root = player.gameObject;
            return ParticleSystemInstance.IsPrefabRoot(player.Prefab) &&
                (!PrefabUtility.IsPartOfPrefabInstance(root) || PrefabUtility.IsOutermostPrefabInstanceRoot(root)) &&
                !root.TryGetComponent<ParticleSystem>(out _);
        }

        /// <summary>
        /// Player を取り除き、配置を再生用 Prefab のインスタンスへ一括で戻す
        /// </summary>
        /// <param name="players">変換元の配置</param>
        private static void TryRestore(AutoPooledParticleSystem[] players) {
            var settings = new ConvertToPrefabInstanceSettings {
                objectMatchMode = ObjectMatchMode.ByHierarchy,
                componentsNotMatchedBecomesOverride = true,
                gameObjectsNotMatchedBecomesOverride = true,
                recordPropertyOverridesOfMatches = true,
                changeRootNameToAssetName = false,
            };
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Convert to Particle System Prefab");
            var roots = new GameObject[players.Length];
            try {
                for (var i = 0; i < players.Length; i++) {
                    var player = players[i];
                    var root = player.gameObject;
                    var prefab = player.Prefab.gameObject;
                    var playOnEnable = player.enabled && player.PlayOnEnable;
                    var speed = player.PlaybackSpeed;
                    var existingSystems = new HashSet<ParticleSystem>(root.GetComponentsInChildren<ParticleSystem>(true));
                    roots[i] = root;
                    if (PrefabUtility.IsOutermostPrefabInstanceRoot(root)) {
                        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.UserAction);
                    }

                    Undo.DestroyObjectImmediate(player);
                    PrefabUtility.ConvertToPrefabInstance(root, prefab, settings, InteractionMode.UserAction);
                    if (!root.TryGetComponent<ParticleSystem>(out var particles)) {
                        Undo.RevertAllDownToGroup(undoGroup);
                        EditorUtility.DisplayDialog("Convert to Particle System Prefab", "The prefab could not be restored.", "OK");
                        return;
                    }

                    foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true)) {
                        if (existingSystems.Contains(system) || PrefabUtility.GetCorrespondingObjectFromSource(system) == null) {
                            continue;
                        }

                        Undo.RecordObject(system, "Restore particle playback settings");
                        var main = system.main;
                        main.simulationSpeed *= speed;
                        if (system == particles || !playOnEnable) {
                            main.playOnAwake = playOnEnable;
                        }
                        PrefabUtility.RecordPrefabInstancePropertyModifications(system);
                    }
                }
            }
            catch (System.Exception exception) when (exception is System.ArgumentException or System.InvalidOperationException) {
                Undo.RevertAllDownToGroup(undoGroup);
                EditorUtility.DisplayDialog("Convert to Particle System Prefab", exception.Message, "OK");
                return;
            }

            Undo.CollapseUndoOperations(undoGroup);
            Selection.objects = roots;
        }

        /// <summary>
        /// 選択階層から重複のない変換対象を集める
        /// </summary>
        /// <typeparam name="T">変換対象のコンポーネント</typeparam>
        private static T[] GetSelectedPlacements<T>() where T : Component {
            var sources = new List<T>();
            foreach (var root in Selection.GetTransforms(SelectionMode.TopLevel | SelectionMode.Editable)) {
                if (root.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(root)) {
                    CollectParticlePlacements(root, sources);
                }
            }

            return sources.ToArray();
        }

        /// <summary>
        /// 最初に対象コンポーネントが見つかった GameObject を配置のルートとして集める
        /// </summary>
        /// <typeparam name="T">変換対象のコンポーネント</typeparam>
        /// <param name="root">探索を開始する Transform</param>
        /// <param name="sources">変換元の配置の追加先</param>
        private static void CollectParticlePlacements<T>(Transform root, List<T> sources) where T : Component {
            if (root.TryGetComponent<T>(out var source)) {
                sources.Add(source);
                return;
            }

            foreach (Transform child in root) {
                CollectParticlePlacements(child, sources);
            }
        }

        /// <summary>
        /// 変換で影響を受ける参照を表示し、続行するかを確認する
        /// </summary>
        /// <param name="title">変換コマンドの表示名</param>
        /// <param name="references">影響を受ける参照</param>
        private static bool ConfirmReferenceChanges(string title, List<Reference> references) {
            if (references.Count == 0) {
                return true;
            }

            const int maxDisplayedReferences = 8;
            var details = string.Join("\n", references.Take(maxDisplayedReferences).Select(reference =>
                $"{reference.Source.name} · {reference.Property} → {reference.Target.name}"));
            if (references.Count > maxDisplayedReferences) {
                details += $"\n…and {references.Count - maxDisplayedReferences} more.";
            }

            return EditorUtility.DisplayDialog(title,
                $"{references.Count} references found in the loaded scenes may be affected.\n\n{details}",
                "Convert Anyway", "Cancel");
        }

        /// <summary>
        /// 既存の再生用 Prefab を使うか、保存先を選んでから配置を変換する
        /// </summary>
        /// <param name="sources">変換元の配置</param>
        private static bool ConvertSelection(ParticleSystem[] sources) {
            var prefabs = sources.Select(GetReusablePrefab).ToArray();
            if (prefabs.All(prefab => prefab != null)) {
                return TryReplace(sources, prefabs, true);
            }

            var source = sources[0];
            var path = EditorUtility.SaveFilePanelInProject(
                "Save ParticleSystem Prefab", $"{source.name} Particles", "prefab", "Choose a new prefab asset path.");
            if (string.IsNullOrEmpty(path)) {
                return false;
            }

            if (AssetDatabase.LoadMainAssetAtPath(path) != null) {
                EditorUtility.DisplayDialog("Convert Particle System", "Choose a path for a new prefab.", "OK");
                return false;
            }

            return TryConvert(source, path);
        }

        /// <summary>
        /// 一括変換で配置ごとの粒子設定を維持できるかを確認する
        /// </summary>
        /// <param name="sources">変換元の配置</param>
        private static bool CanConvertTogether(ParticleSystem[] sources) {
            if (sources.Length == 1 || sources.All(source => GetReusablePrefab(source) != null)) {
                return true;
            }

            EditorUtility.DisplayDialog("Convert Particle System",
                "Batch conversion requires prefab roots without component overrides. Convert custom particle placements individually.", "OK");
            return false;
        }

        /// <summary>
        /// 配置ごとの設定を失わずに再利用できる ParticleSystem Prefab を取得する
        /// </summary>
        /// <param name="source">変換元の配置</param>
        private static ParticleSystem GetReusablePrefab(ParticleSystem source) {
            var root = source.gameObject;
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(root)) {
                return null;
            }

            var prefab = PrefabUtility.GetCorrespondingObjectFromSource(source);
            if (!ParticleSystemInstance.IsPrefabRoot(prefab)) {
                return null;
            }

            // 配置のルート名と Transform は変換後も元の GameObject 上に残る。
            var modifications = PrefabUtility.GetPropertyModifications(root);
            if (modifications != null && modifications.Any(modification =>
                modification.target != prefab.transform &&
                (modification.target != prefab.gameObject || modification.propertyPath != "m_Name"))) {
                return null;
            }

            return PrefabUtility.GetAddedComponents(root).Count == 0 &&
                PrefabUtility.GetRemovedComponents(root).Count == 0 &&
                PrefabUtility.GetAddedGameObjects(root).Count == 0 &&
                PrefabUtility.GetRemovedGameObjects(root).Count == 0 ? prefab : null;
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
