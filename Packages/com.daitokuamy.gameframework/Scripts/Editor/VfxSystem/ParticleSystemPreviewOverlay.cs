using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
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
        // 入力された時刻への再計算を複数の Editor フレームに分ける。
        private const float SeekStep = 0.5f;

        private static AutoPooledParticleSystem s_selectedPlayer;
        private static AutoPooledParticleSystem s_player;
        private static ParticleSystem s_prefab;
        private static ParticleSystemInstance s_instance;
        private static (ParticleSystem System, ParticleSystemRenderer Renderer, bool Emits)[] s_layers;
        private static ParticleSystem.Particle[] s_particles;
        private static Hash128 s_prefabDependencyHash;
        private static float? s_speed;
        private static float? s_seekTime;
        private static int s_simulateLayers;
        private static float s_time;
        private static double s_previousUpdate;
        private static bool s_playing;
        private static bool s_resimulate = true;
        private static bool s_showBounds;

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
                if (GUILayout.Button(s_playing ? "Pause" : "Play", EditorStyles.miniButtonLeft) && EnsureInstance(player)) {
                    if (!s_playing && s_seekTime == null && s_time > 0.0f && !s_instance.Root.IsAlive(true)) {
                        Seek(0.0f);
                    }

                    s_playing = !s_playing;
                    s_previousUpdate = EditorApplication.timeSinceStartup;
                }

                if (GUILayout.Button("Restart", EditorStyles.miniButtonMid) && EnsureInstance(player)) {
                    Seek(0.0f);
                    s_playing = true;
                    s_previousUpdate = EditorApplication.timeSinceStartup;
                }

                using (new EditorGUI.DisabledScope(s_instance == null)) {
                    if (GUILayout.Button("Stop", EditorStyles.miniButtonRight)) {
                        DisposePreview();
                    }
                }
            }

            DrawPreviewSettings(player);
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
            s_prefabDependencyHash = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(s_prefab));
            s_instance = new ParticleSystemInstance(root);
            var systems = root.GetComponentsInChildren<ParticleSystem>(true);
            s_layers = new (ParticleSystem, ParticleSystemRenderer, bool)[systems.Length];
            for (var i = 0; i < systems.Length; i++) {
                var system = systems[i];
                s_layers[i] = (system, system.GetComponent<ParticleSystemRenderer>(), system.emission.enabled);
            }

            s_instance.SyncTransform(player.transform);
            root.gameObject.SetActive(true);
            s_instance.Clear();
            ApplyLayerSettings();
            s_previousUpdate = EditorApplication.timeSinceStartup;
            EditorApplication.update += UpdatePreview;
            EditorApplication.projectChanged += OnProjectChanged;
            SceneView.duringSceneGui += DrawBounds;
            EditorApplication.quitting += DisposePreview;
            AssemblyReloadEvents.beforeAssemblyReload += DisposePreview;
            return true;
        }

        /// <summary>
        /// プレビューの再生状態に関係なく選択と Play Mode の変更を監視する
        /// </summary>
        [InitializeOnLoadMethod]
        private static void InitializeSelectionPreview() {
            Selection.selectionChanged += OnSelectionChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.delayCall += OnSelectionChanged;
        }

        /// <summary>
        /// 新たに選択された Player のプレビューを先頭から再生する
        /// </summary>
        private static void OnSelectionChanged() {
            var player = GetSelectedPlayer();
            if (player == s_selectedPlayer) {
                return;
            }

            s_selectedPlayer = player;
            DisposePreview();
            if (player != null && ParticleSystemInstance.IsPrefabRoot(player.Prefab) && EnsureInstance(player)) {
                s_playing = true;
                SceneView.RepaintAll();
            }
        }

        /// <summary>
        /// 数値入力、粒子の統計、プレビュー階層の表示設定を描画する
        /// </summary>
        /// <param name="player">選択中の Player</param>
        private static void DrawPreviewSettings(AutoPooledParticleSystem player) {
            var speed = s_speed ?? player.PlaybackSpeed;
            var enteredSpeed = EditorGUILayout.FloatField("Playback Speed", speed);
            if (enteredSpeed != speed && float.IsFinite(enteredSpeed)) {
                s_speed = Mathf.Max(0.0f, enteredSpeed);
            }

            var time = s_seekTime ?? s_time;
            var enteredTime = EditorGUILayout.DelayedFloatField("Playback Time", time);
            if (enteredTime != time && float.IsFinite(enteredTime) && EnsureInstance(player)) {
                s_playing = false;
                Seek(Mathf.Max(0.0f, enteredTime));
            }

            var (count, minSpeed, maxSpeed) = GetParticleStats();
            EditorGUILayout.LabelField("Particles", count.ToString());
            EditorGUILayout.LabelField("Speed Range", $"{minSpeed:0.0} - {maxSpeed:0.0}");

            var layers = InternalEditorUtility.LayerMaskToConcatenatedLayersMask(s_simulateLayers);
            var selectedLayers = EditorGUILayout.MaskField(
                new GUIContent("Simulate Layers", "Filter child systems in this preview. Nothing uses every child layer."),
                layers, InternalEditorUtility.layers);
            if (selectedLayers != layers) {
                s_simulateLayers = InternalEditorUtility.ConcatenatedLayersMaskToLayerMask(selectedLayers);
                if (s_instance != null) {
                    ApplyLayerSettings();
                    Seek(s_seekTime ?? s_time);
                }
            }

            s_resimulate = EditorGUILayout.ToggleLeft("Resimulate", s_resimulate);
            s_showBounds = EditorGUILayout.ToggleLeft("Show Bounds", s_showBounds);
        }

        /// <summary>
        /// プレビューを指定時刻まで先頭から再計算する
        /// </summary>
        /// <param name="time">到達する時刻（秒）</param>
        private static void Seek(float time) {
            s_instance.Clear();
            s_time = 0.0f;
            s_seekTime = time > 0.0f ? time : null;
            SceneView.RepaintAll();
        }

        /// <summary>
        /// プレビュー用の子システムの発生と Renderer の表示を切り替える
        /// </summary>
        private static void ApplyLayerSettings() {
            if (s_layers == null) {
                return;
            }

            foreach (var (system, renderer, emits) in s_layers) {
                var isRoot = system == s_instance.Root;
                var included = isRoot || s_simulateLayers == 0 || (s_simulateLayers & (1 << system.gameObject.layer)) != 0;
                var emission = system.emission;
                emission.enabled = emits && included;
                renderer.forceRenderingOff = !included;
            }

            SceneView.RepaintAll();
        }

        /// <summary>
        /// 表示中の粒子の数と最小・最大速度を取得する
        /// </summary>
        private static (int Count, float MinSpeed, float MaxSpeed) GetParticleStats() {
            if (s_layers == null) {
                return default;
            }

            var count = 0;
            var minSpeed = float.PositiveInfinity;
            var maxSpeed = 0.0f;
            foreach (var (system, renderer, _) in s_layers) {
                var particleCount = system.particleCount;
                if (!renderer.enabled || renderer.forceRenderingOff || particleCount == 0) {
                    continue;
                }

                if (s_particles == null || s_particles.Length < particleCount) {
                    s_particles = new ParticleSystem.Particle[Mathf.NextPowerOfTwo(particleCount)];
                }

                var read = system.GetParticles(s_particles);
                count += read;
                for (var i = 0; i < read; i++) {
                    var speed = s_particles[i].totalVelocity.magnitude;
                    minSpeed = Mathf.Min(minSpeed, speed);
                    maxSpeed = Mathf.Max(maxSpeed, speed);
                }
            }

            return count == 0 ? default : (count, minSpeed, maxSpeed);
        }

        /// <summary>
        /// 表示中の粒子 Renderer の Bounds を Scene View に描画する
        /// </summary>
        /// <param name="sceneView">描画対象の Scene View</param>
        private static void DrawBounds(SceneView sceneView) {
            if (!s_showBounds || Event.current.type != EventType.Repaint) {
                return;
            }

            using (new Handles.DrawingScope(Color.green)) {
                foreach (var (system, renderer, _) in s_layers) {
                    if (renderer.enabled && !renderer.forceRenderingOff && system.particleCount > 0) {
                        var bounds = renderer.bounds;
                        Handles.DrawWireCube(bounds.center, bounds.size);
                    }
                }
            }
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

            var moved = s_instance.SyncTransform(s_player.transform);
            if (moved && s_resimulate) {
                Seek(s_seekTime ?? s_time);
            }

            var now = EditorApplication.timeSinceStartup;
            var delta = Mathf.Min(Mathf.Min((float)(now - s_previousUpdate), 0.1f) *
                (s_speed ?? s_player.PlaybackSpeed), SeekStep);
            s_previousUpdate = now;
            if (s_seekTime is float targetTime) {
                var nextTime = Mathf.Min(s_time + SeekStep, targetTime);
                s_instance.Root.Simulate(nextTime - s_time, true, s_time == 0.0f, true);
                s_time = nextTime;
                if (s_time >= targetTime) {
                    s_seekTime = null;
                }
                moved = true;
            }
            else if (s_playing && delta > 0.0f) {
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
        /// 参照する Prefab の変更を一時インスタンスに反映する
        /// </summary>
        private static void OnProjectChanged() {
            var player = GetSelectedPlayer();
            if (player == null || player != s_player || player.Prefab != s_prefab ||
                !ParticleSystemInstance.IsPrefabRoot(s_prefab)) {
                return;
            }

            var hash = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(s_prefab));
            if (hash == s_prefabDependencyHash) {
                return;
            }

            var time = s_resimulate ? s_seekTime ?? s_time : 0.0f;
            var playing = s_playing;
            DisposePreview();
            if (EnsureInstance(player)) {
                Seek(time);
                s_playing = playing;
            }
        }

        /// <summary>
        /// Play Mode への遷移時に編集プレビューを破棄する
        /// </summary>
        /// <param name="state">変更されたモード</param>
        private static void OnPlayModeChanged(PlayModeStateChange state) {
            if (state == PlayModeStateChange.ExitingEditMode) {
                s_selectedPlayer = null;
                DisposePreview();
            }
            else if (state == PlayModeStateChange.EnteredEditMode) {
                OnSelectionChanged();
            }
        }

        /// <summary>
        /// 編集時の購読と一時インスタンスを解放する
        /// </summary>
        private static void DisposePreview() {
            EditorApplication.update -= UpdatePreview;
            EditorApplication.projectChanged -= OnProjectChanged;
            SceneView.duringSceneGui -= DrawBounds;
            EditorApplication.quitting -= DisposePreview;
            AssemblyReloadEvents.beforeAssemblyReload -= DisposePreview;
            if (s_instance?.Root != null) {
                Object.DestroyImmediate(s_instance.Root.gameObject);
            }

            s_instance = null;
            s_layers = null;
            s_particles = null;
            s_player = null;
            s_prefab = null;
            s_playing = false;
            s_time = 0.0f;
            s_seekTime = null;
            SceneView.RepaintAll();
        }
    }
}
