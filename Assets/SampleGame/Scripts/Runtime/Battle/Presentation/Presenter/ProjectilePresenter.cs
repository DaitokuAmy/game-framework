using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.ProjectileSystem;
using SampleGame.Battle.Application;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 防衛戦で発射した弾を再生する
    /// </summary>
    public sealed class ProjectilePresenter : IProjectileViewPort, IDisposable {
        /// <summary>実弾の初速</summary>
        private const float Speed = 95.0f;
        /// <summary>照射を開始したときのビーム先端速度</summary>
        private const float BeamSpeed = 1000.0f;

        /// <summary>
        /// プールへ返却した後も発射ごとの移動結果を保持する
        /// </summary>
        private sealed class ProjectileHandle : IProjectileHandle {
            private readonly IBulletProjectileController _controller;
            private readonly ProjectilePlayer.Handle _handle;

            /// <inheritdoc/>
            public Vector3 Position => _controller.Position;
            /// <inheritdoc/>
            public bool IsDone => !_handle.IsValid || _handle.IsDone;

            /// <summary>
            /// 弾道と再生ハンドルをひも付ける
            /// </summary>
            /// <param name="controller">発射ごとの弾道</param>
            /// <param name="handle">再生ハンドル</param>
            public ProjectileHandle(IBulletProjectileController controller, ProjectilePlayer.Handle handle) {
                _controller = controller;
                _handle = handle;
            }

            /// <inheritdoc/>
            public void Hit(Vector3 point, Vector3 normal) {
                if (normal.sqrMagnitude <= Mathf.Epsilon) {
                    normal = _controller.Rotation * Vector3.back;
                }

                _handle.Hit(new RaycastHit { point = point, normal = normal });
                _handle.Stop(point);
            }
        }

        private readonly Dictionary<string, (Transform Origin, ProjectilePlayer.Handle Handle)> _beams = new();
        private readonly ProjectileManager _projectileManager = new();

        /// <summary>
        /// 接触判定に先立って弾の表示を進める
        /// </summary>
        /// <param name="scheduler">セッションの更新先</param>
        public ProjectilePresenter(UpdateScheduler scheduler) {
            _projectileManager.RegisterLateUpdate(scheduler, (int)LateUpdateOrder.Collision);
        }

        /// <inheritdoc/>
        public IProjectileHandle Play(GameObject prefab, Ray ray, float distance) {
            var controller = new ShotBulletProjectileController(ray.origin, Quaternion.LookRotation(ray.direction), Speed, 0.0f, 0.0f, distance, 0.0f);
            var handle = _projectileManager.Play(prefab, controller, Vector3.one);
            return new ProjectileHandle(controller, handle);
        }

        /// <inheritdoc/>
        public void ShowBeam(string ownerId, GameObject prefab, Ray path, float range) {
            var rotation = Quaternion.LookRotation(path.direction);
            if (_beams.TryGetValue(ownerId, out var beam)) {
                beam.Origin.SetPositionAndRotation(path.origin, rotation);
                return;
            }

            var origin = new GameObject("Beam Origin").transform;
            origin.SetPositionAndRotation(path.origin, rotation);
            var obstacleMask = LayerUtility.GetLayerMask(LayerType.Default, LayerType.Environment, LayerType.BeamTarget);
            var controller = new ParticleBeamProjectileController(
                origin, Vector3.zero, Quaternion.identity, BeamSpeed, BeamSpeed, obstacleMask, 0.0f, range, 0.0f);
            var handle = _projectileManager.Play(prefab, controller, Vector3.one);
            _beams.Add(ownerId, (origin, handle));
        }

        /// <inheritdoc/>
        public void HideBeam(string ownerId) {
            if (_beams.Remove(ownerId, out var beam)) {
                beam.Handle.Dispose();
                UnityEngine.Object.Destroy(beam.Origin.gameObject);
            }
        }

        /// <inheritdoc/>
        public void StopAll() {
            foreach (var beam in _beams.Values) {
                beam.Handle.Dispose();
                UnityEngine.Object.Destroy(beam.Origin.gameObject);
            }
            _beams.Clear();
            _projectileManager.StopAll(true);
        }

        /// <inheritdoc/>
        public void Dispose() {
            StopAll();
            _projectileManager.Dispose();
        }
    }
}
