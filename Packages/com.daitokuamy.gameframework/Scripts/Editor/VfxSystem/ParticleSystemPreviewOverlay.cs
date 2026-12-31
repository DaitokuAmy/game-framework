using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameFramework.VfxSystem {
    /// <summary>
    /// 選択中の Player を編集時の Scene View でプレビューする
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    [Overlay(typeof(SceneView), "GameFramework.ParticleSystemPreview", "Particle System Preview", true)]
    internal sealed class ParticleSystemPreviewOverlay : IMGUIOverlay, ITransientOverlay {
        private static AutoPooledParticleSystem s_player;
        private static ParticleSystem s_prefab;
        private static ParticleSystemInstance s_instance;
        private static float s_time;
        private static double s_previousUpdate;
        private static bool s_playing;

        /// <inheritdoc/>
        public bool visible => GetSelectedPlayer() != null;

        /// <inheritdoc/>
        public override void OnGUI() {
            var player = GetSelectedPlayer();
            if (player == null) {
                return;
            }

            if (!ParticleSystemInstance.IsPrefabRoot(player.Prefab)) {
                EditorGUILayout.HelpBox("Assign a ParticleSystem prefab root.", MessageType.Info);
                return;
            }

            using (new EditorGUILayout.HorizontalScope()) {
                if (GUILayout.Button(s_playing ? "Pause" : "Play") && EnsureInstance(player)) {
                    if (!s_playing && s_time > 0.0f && !s_instance.Root.IsAlive(true)) {
                        s_time = 0.0f;
                        s_instance.Clear();
                    }

                    s_playing = !s_playing;
                    s_previousUpdate = EditorApplication.timeSinceStartup;
                }

                using (new EditorGUI.DisabledScope(s_instance == null)) {
                    if (GUILayout.Button("Stop")) {
                        DisposePreview();
                    }
                }
            }

            var maximum = Mathf.Max(5.0f, player.Prefab.main.duration, Mathf.Ceil(s_time));
            EditorGUI.BeginChangeCheck();
            var time = EditorGUILayout.Slider("Time (s)", s_time, 0.0f, maximum);
            if (EditorGUI.EndChangeCheck() && EnsureInstance(player)) {
                s_playing = false;
                s_time = time;
                s_instance.SyncTransform(player.transform);
                s_instance.Root.Simulate(time, true, true, true);
                SceneView.RepaintAll();
            }
        }

        /// <summary>
        /// 選択した Player のシーンに保存対象外のプレビューを生成する
        /// </summary>
        /// <param name="player">プレビューする Player</param>
        internal static bool EnsureInstance(AutoPooledParticleSystem player) {
            if (s_instance != null && s_player == player && s_prefab == player.Prefab) {
                return true;
            }

            DisposePreview();
            if (!ParticleSystemInstance.HasSupportedComponents(player.Prefab.gameObject)) {
                Debug.LogWarning("A preview prefab must contain only transforms and particle systems.", player);
                return false;
            }

            var parameters = new InstantiateParameters { scene = player.gameObject.scene };
            var root = Object.Instantiate(player.Prefab, parameters);
            foreach (var child in root.GetComponentsInChildren<Transform>(true)) {
                child.gameObject.hideFlags = HideFlags.HideAndDontSave;
            }

            // シーンから除外された一時インスタンスをプレビュー対象のステージに戻す。
            if (root.gameObject.scene != player.gameObject.scene) {
                SceneManager.MoveGameObjectToScene(root.gameObject, player.gameObject.scene);
            }

            s_player = player;
            s_prefab = player.Prefab;
            s_instance = new ParticleSystemInstance(root);
            s_instance.SyncTransform(player.transform);
            root.gameObject.SetActive(true);
            s_instance.Clear();
            s_previousUpdate = EditorApplication.timeSinceStartup;
            EditorApplication.update += UpdatePreview;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.quitting += DisposePreview;
            AssemblyReloadEvents.beforeAssemblyReload += DisposePreview;
            Selection.selectionChanged += DisposePreview;
            return true;
        }

        /// <summary>
        /// 編集時の選択から現在のステージにある Player を取得する
        /// </summary>
        private static AutoPooledParticleSystem GetSelectedPlayer() {
            var selected = Selection.activeGameObject;
            if (EditorApplication.isPlayingOrWillChangePlaymode || selected == null || Selection.count != 1 ||
                EditorUtility.IsPersistent(selected) || !StageUtility.GetCurrentStageHandle().Contains(selected)) {
                return null;
            }

            return selected.GetComponent<AutoPooledParticleSystem>();
        }

        /// <summary>
        /// 時間を進めて選択位置で粒子を表示する
        /// </summary>
        private static void UpdatePreview() {
            if (GetSelectedPlayer() != s_player || s_player == null || s_prefab != s_player.Prefab ||
                s_instance.Root == null || SceneView.sceneViews.Count == 0) {
                DisposePreview();
                return;
            }

            var source = s_player.transform;
            var target = s_instance.Root.transform;
            var moved = target.position != source.position || target.rotation != source.rotation ||
                target.localScale != source.lossyScale;
            if (moved) {
                s_instance.SyncTransform(source);
            }

            var now = EditorApplication.timeSinceStartup;
            var delta = Mathf.Min((float)(now - s_previousUpdate), 0.1f) * s_player.PlaybackSpeed;
            s_previousUpdate = now;
            if (s_playing && delta > 0.0f) {
                s_instance.Root.Simulate(delta, true, s_time == 0.0f, false);
                s_time += delta;
                s_playing = s_instance.Root.IsAlive(true);
                moved = true;
            }

            if (moved) {
                SceneView.RepaintAll();
            }
        }

        /// <summary>
        /// Play Mode への遷移時に編集プレビューを破棄する
        /// </summary>
        /// <param name="state">変更されたモード</param>
        private static void OnPlayModeChanged(PlayModeStateChange state) {
            if (state == PlayModeStateChange.ExitingEditMode) {
                DisposePreview();
            }
        }

        /// <summary>
        /// 編集時の購読と一時インスタンスを解放する
        /// </summary>
        private static void DisposePreview() {
            EditorApplication.update -= UpdatePreview;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.quitting -= DisposePreview;
            AssemblyReloadEvents.beforeAssemblyReload -= DisposePreview;
            Selection.selectionChanged -= DisposePreview;
            if (s_instance?.Root != null) {
                Object.DestroyImmediate(s_instance.Root.gameObject);
            }

            s_instance = null;
            s_player = null;
            s_prefab = null;
            s_playing = false;
            s_time = 0.0f;
            SceneView.RepaintAll();
        }
    }
}
