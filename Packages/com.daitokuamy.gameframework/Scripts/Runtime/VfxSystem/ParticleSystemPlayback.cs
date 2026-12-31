using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace GameFramework.VfxSystem {
    /// <summary>
    /// 配置用 ParticleSystem の Manager を起動し、PlayerLoop とカメラ設定を管理する
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ParticleSystemPlayback {
        private static readonly HashSet<Camera> ExcludedCameras = new();

        private static ParticleSystemPoolManager s_manager;
        private static bool s_quitting;

        /// <summary>未計測の Prefab のローカル可視判定範囲</summary>
        internal static Bounds DefaultCullingBounds => new(Vector3.zero, Vector3.one * 2.0f);

        /// <summary>
        /// Prefab が共有する貸出判定範囲をローカル座標で取得する
        /// </summary>
        /// <param name="prefab">ルートの ParticleSystem Prefab 参照</param>
        public static Bounds GetCullingBounds(ParticleSystem prefab) {
            return GetCullingBounds(prefab, null);
        }

        /// <summary>
        /// 指定した Pool で計測した Prefab のローカル可視判定範囲を取得する
        /// </summary>
        /// <param name="prefab">ルートの ParticleSystem Prefab 参照</param>
        /// <param name="poolTag">Pool のタグ。未指定はデフォルト Pool</param>
        public static Bounds GetCullingBounds(ParticleSystem prefab, string poolTag) {
            return s_manager != null && prefab != null
                ? s_manager.GetCullingBounds(prefab, NormalizePoolTag(poolTag))
                : DefaultCullingBounds;
        }

        /// <summary>
        /// 指定した Pool の返却済みインスタンスとキャッシュを破棄し、貸出中のインスタンスは返却時に破棄する
        /// </summary>
        /// <param name="poolTag">対象 Pool のタグ。null、空文字、空白のみの場合はデフォルト Pool</param>
        public static void ClearCache(string poolTag) {
            if (s_manager != null) {
                s_manager.ClearCache(NormalizePoolTag(poolTag));
            }
        }

        /// <summary>
        /// デフォルトを含むすべての Pool のキャッシュを解放する
        /// </summary>
        public static void ClearAllCaches() {
            if (s_manager != null) {
                s_manager.ClearAllCaches();
            }
        }

        /// <summary>
        /// 実行中に Game カメラをプールの可視判定から除外するかを設定する
        /// </summary>
        /// <param name="camera">対象カメラ</param>
        /// <param name="excluded">true で除外し、false で自動検出に戻す</param>
        public static void SetCameraExcludedFromCulling(Camera camera, bool excluded) {
            if (!Application.isPlaying || s_quitting || camera == null) {
                return;
            }

            if (excluded) {
                ExcludedCameras.RemoveWhere(candidate => candidate == null);
                ExcludedCameras.Add(camera);
            }
            else {
                ExcludedCameras.Remove(camera);
            }
        }

        /// <summary>
        /// カメラがプールの可視判定から除外されているかを調べる
        /// </summary>
        /// <param name="camera">対象カメラ</param>
        internal static bool IsCameraExcludedFromCulling(Camera camera) {
            return ExcludedCameras.Contains(camera);
        }

        /// <summary>
        /// タグ未指定の値をデフォルト Pool のキーに揃える
        /// </summary>
        /// <param name="poolTag">Player または API に指定されたタグ</param>
        internal static string NormalizePoolTag(string poolTag) {
            return string.IsNullOrWhiteSpace(poolTag) ? string.Empty : poolTag;
        }

        /// <summary>
        /// 再生要求を登録し、必要に応じて Manager を生成する
        /// </summary>
        /// <param name="player">再生を要求した Player</param>
        internal static void Play(AutoPooledParticleSystem player) {
            if (!Application.isPlaying || s_quitting || !player.isActiveAndEnabled) {
                return;
            }

            if (!ParticleSystemInstance.IsPrefabRoot(player.Prefab)) {
                Debug.LogWarning("Assign a prefab with a ParticleSystem on its root to the Auto Pooled Particle System.", player);
                return;
            }

            if (s_manager == null) {
                if (!SetUpdateInstalled(true)) {
                    Debug.LogError("Cannot locate the ParticleSystem update in the current PlayerLoop.", player);
                    return;
                }

                var root = new GameObject(nameof(ParticleSystemPoolManager));
                Object.DontDestroyOnLoad(root);
                s_manager = root.AddComponent<ParticleSystemPoolManager>();
            }

            s_manager.Play(player);
        }

        /// <summary>
        /// Manager が存在する場合に再生要求を解除する
        /// </summary>
        /// <param name="player">停止する Player</param>
        internal static void Stop(AutoPooledParticleSystem player) {
            if (s_manager != null && !s_quitting) {
                s_manager.Stop(player);
            }
        }

        /// <summary>
        /// Manager が存在する場合に再生速度を更新する
        /// </summary>
        /// <param name="player">速度を変更した Player</param>
        internal static void UpdateSpeed(AutoPooledParticleSystem player) {
            if (s_manager != null && !s_quitting) {
                s_manager.UpdateSpeed(player);
            }
        }

        /// <summary>
        /// Manager の所有する PlayerLoop 登録を解除する
        /// </summary>
        /// <param name="manager">破棄される Manager</param>
        internal static void Detach(ParticleSystemPoolManager manager) {
            if (s_manager == manager) {
                s_manager = null;
                SetUpdateInstalled(false);
            }
        }

        /// <summary>
        /// ドメインリロードの設定にかかわらず再生開始時に静的状態を初期化する
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() {
            SetUpdateInstalled(false);
            s_manager = null;
            ExcludedCameras.Clear();
            s_quitting = false;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        /// <summary>
        /// 終了中の Manager 生成を抑止する
        /// </summary>
        private static void OnQuitting() {
            s_quitting = true;
        }

        /// <summary>
        /// Shuriken のネイティブ更新が始まる直前に処理を登録または解除する
        /// </summary>
        /// <param name="install">登録するか</param>
        private static bool SetUpdateInstalled(bool install) {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            var phases = loop.subSystemList;
            for (var i = 0; i < phases.Length; i++) {
                if (phases[i].type != typeof(PreLateUpdate)) {
                    continue;
                }

                if (phases[i].subSystemList == null) {
                    return false;
                }

                var systems = new List<PlayerLoopSystem>(phases[i].subSystemList);
                var removed = systems.RemoveAll(system => system.type == typeof(ParticleSystemPlayback));
                if (install) {
                    var index = systems.FindIndex(system => system.type == typeof(PreLateUpdate.ParticleSystemBeginUpdateAll));
                    if (index < 0) {
                        return false;
                    }

                    systems.Insert(index, new PlayerLoopSystem {
                        type = typeof(ParticleSystemPlayback),
                        updateDelegate = UpdateParticles,
                    });
                }

                if (install || removed > 0) {
                    phases[i].subSystemList = systems.ToArray();
                    PlayerLoop.SetPlayerLoop(loop);
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// 稼働中の Manager で粒子の状態と Transform を更新する
        /// </summary>
        private static void UpdateParticles() {
            if (s_manager != null && !s_quitting) {
                s_manager.UpdateParticles();
            }
        }
    }
}
