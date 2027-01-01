using UnityEngine;

namespace GameFramework.VfxSystem {
    /// <summary>
    /// 実行時とプレビューの ParticleSystem インスタンスを操作する
    /// </summary>
    internal sealed class ParticleSystemInstance {
        private readonly ParticleSystem[] _particleSystems;
        private readonly float[] _simulationSpeeds;

        /// <summary>インスタンスのルート</summary>
        internal ParticleSystem Root { get; }
        /// <summary>インスタンスの子階層を含む Renderer</summary>
        internal ParticleSystemRenderer[] Renderers { get; }

        /// <summary>
        /// 再生と返却に必要な参照と Prefab の速度を取得する
        /// </summary>
        /// <param name="root">インスタンスのルート</param>
        internal ParticleSystemInstance(ParticleSystem root) {
            Root = root;
            Renderers = root.GetComponentsInChildren<ParticleSystemRenderer>(true);
            _particleSystems = root.GetComponentsInChildren<ParticleSystem>(true);
            _simulationSpeeds = new float[_particleSystems.Length];
            for (var i = 0; i < _particleSystems.Length; i++) {
                var main = _particleSystems[i].main;
                _simulationSpeeds[i] = main.simulationSpeed;
                main.playOnAwake = false;
                main.stopAction = ParticleSystemStopAction.None;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            }
        }

        /// <summary>
        /// ParticleSystem Prefab のルート参照として有効かを調べる
        /// </summary>
        /// <param name="prefab">検査する参照</param>
        internal static bool IsPrefabRoot(ParticleSystem prefab) {
            return prefab != null && !prefab.gameObject.scene.IsValid() && prefab.transform.parent == null;
        }

        /// <summary>
        /// 繰り返しの貸出やエディタでの複製に適した粒子専用の階層かを調べる
        /// </summary>
        /// <param name="root">検査する階層のルート</param>
        internal static bool HasSupportedComponents(GameObject root) {
            foreach (var component in root.GetComponentsInChildren<Component>(true)) {
                if (component is not (Transform or ParticleSystem or ParticleSystemRenderer)) {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// インスタンスの階層を保ったまま配置元の Transform に同期する
        /// </summary>
        /// <param name="source">配置元の Transform</param>
        /// <returns>インスタンスの位置・回転・スケールを変更した場合は true</returns>
        internal bool SyncTransform(Transform source) {
            var target = Root.transform;
            var position = source.position;
            var rotation = source.rotation;
            var scale = source.lossyScale;
            if (target.position == position && target.rotation == rotation && target.localScale == scale) {
                return false;
            }

            target.SetPositionAndRotation(position, rotation);
            target.localScale = scale;
            return true;
        }

        /// <summary>
        /// Renderer のワールド Bounds をインスタンスのルート座標に変換して加える
        /// </summary>
        /// <param name="bounds">計測済みのローカル Bounds</param>
        /// <returns>有効な Renderer の Bounds を計測できた場合は true</returns>
        internal bool TryMeasureBounds(ref Bounds bounds) {
            var root = Root.transform;
            var scale = root.localScale;
            if (scale.x == 0.0f || scale.y == 0.0f || scale.z == 0.0f) {
                return false;
            }

            var worldToLocal = root.worldToLocalMatrix;
            var measured = false;
            foreach (var renderer in Renderers) {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) {
                    continue;
                }

                var worldBounds = renderer.bounds;
                var extents = worldBounds.extents;
                if (extents.sqrMagnitude == 0.0f) {
                    continue;
                }

                var x = worldToLocal.MultiplyVector(new Vector3(extents.x, 0.0f, 0.0f));
                var y = worldToLocal.MultiplyVector(new Vector3(0.0f, extents.y, 0.0f));
                var z = worldToLocal.MultiplyVector(new Vector3(0.0f, 0.0f, extents.z));
                var localExtents = Vector3.Max(x, -x) + Vector3.Max(y, -y) + Vector3.Max(z, -z);
                var center = worldToLocal.MultiplyPoint3x4(worldBounds.center);
                if (float.IsInfinity(localExtents.sqrMagnitude) || float.IsNaN(localExtents.sqrMagnitude) ||
                    float.IsInfinity(center.sqrMagnitude) || float.IsNaN(center.sqrMagnitude)) {
                    continue;
                }

                bounds.Encapsulate(center - localExtents);
                bounds.Encapsulate(center + localExtents);
                measured = true;
            }

            return measured;
        }

        /// <summary>
        /// 各 ParticleSystem の基準速度に倍率を適用する
        /// </summary>
        /// <param name="speed">再生速度倍率</param>
        internal void ApplySpeed(float speed) {
            for (var i = 0; i < _particleSystems.Length; i++) {
                var main = _particleSystems[i].main;
                main.simulationSpeed = _simulationSpeeds[i] * speed;
            }
        }

        /// <summary>
        /// 粒子と再生状態を消去する
        /// </summary>
        internal void Clear() {
            Root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
