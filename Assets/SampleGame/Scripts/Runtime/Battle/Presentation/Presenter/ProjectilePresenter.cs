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
        private const float Speed = 95.0f;

        /// <summary>
        /// プールへ返却した後も発射ごとの移動結果を保持する
        /// </summary>
        private sealed class ProjectileHandle : IProjectileHandle {
            private readonly ShotBulletProjectileController _controller;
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
            public ProjectileHandle(ShotBulletProjectileController controller, ProjectilePlayer.Handle handle) {
                _controller = controller;
                _handle = handle;
            }

            /// <inheritdoc/>
            public void Stop(Vector3 point) => _handle.Stop(point);
        }

        private sealed class BeamController : IBeamProjectileController {
            public IBeamProjectile Beam;

            /// <inheritdoc/>
            public Vector3 HeadPosition { get; set; }
            /// <inheritdoc/>
            public Vector3 TailPosition { get; set; }
            /// <inheritdoc/>
            public Quaternion Rotation { get; set; }
            /// <inheritdoc/>
            public float Distance { get; set; }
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

        private readonly Dictionary<string, BeamController> _beams = new();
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
        public void ShowBeam(string ownerId, GameObject prefab, Ray path, float distance, int? targetId) {
            if (!_beams.TryGetValue(ownerId, out var controller)) {
                controller = new BeamController { Beam = UnityEngine.Object.Instantiate(prefab).GetComponent<IBeamProjectile>() };
                _beams.Add(ownerId, controller);
            }

            controller.HeadPosition = path.GetPoint(distance);
            controller.TailPosition = path.origin;
            controller.Rotation = Quaternion.LookRotation(path.direction);
            controller.Distance = distance;
            controller.IsHitting = targetId.HasValue;
            if (!controller.Beam.IsPlaying) {
                controller.Beam.SetActive(true);
                controller.Beam.Play(controller);
            }
            controller.Beam.Tick(Time.deltaTime);
        }

        /// <inheritdoc/>
        public void HideBeam(string ownerId) {
            if (_beams.TryGetValue(ownerId, out var controller) && controller.Beam.IsPlaying) {
                controller.Beam.StopImmediate();
                controller.Beam.SetActive(false);
            }
        }

        /// <inheritdoc/>
        public void StopAll() {
            foreach (var controller in _beams.Values) {
                controller.Beam.StopImmediate();
                controller.Beam.Dispose();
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
