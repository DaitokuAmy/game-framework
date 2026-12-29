using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.CollisionSystem;
using SampleGame.Battle.Application;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// 弾の移動後に軌跡と爆風の接触を検出し、個体 ID で通知する
    /// </summary>
    public sealed class WeaponSensorGateway : IWeaponSensorGateway, IDisposable {
        private const float Range = 80.0f;
        /// <summary>遮蔽物への到達判定で許容する距離誤差の二乗</summary>
        private const float ObstacleArrivalToleranceSquared = 0.000001f;

        /// <summary>
        /// 直前の位置から現在位置までの弾道と、この区間で最初に接触した機体
        /// </summary>
        private sealed class Bullet : ISweepHitCollider {
            public IProjectileHandle Handle;
            public int HitId;
            public float BlastRadius;
            public RaycastHit? Obstacle;
            public int? EnemyId;
            public float Distance = float.PositiveInfinity;
            public Vector3 Point;
            public Vector3 Normal;

            /// <inheritdoc/>
            public Vector3 Start { get; set; }
            /// <inheritdoc/>
            public Vector3 End => Handle.Position;
            /// <inheritdoc/>
            public float Radius => 0.12f;
        }

        /// <summary>
        /// 一度の判定で範囲内の機体をすべて検出する
        /// </summary>
        private sealed class Blast : ISphereHitCollider {
            /// <inheritdoc/>
            public Vector3 Center { get; set; }
            /// <inheritdoc/>
            public float Radius { get; set; }
            /// <summary>パルス判定か</summary>
            public bool Pulse { get; set; }
        }

        /// <summary>
        /// 受け判定と個体を対応付ける
        /// </summary>
        private sealed class Receiver : IHitListener {
            public int EnemyId;
            public int ReceiveId;
            public SphereReceiveCollider Collider;
            public WeaponHitUseCase WeaponHitUseCase;

            /// <inheritdoc/>
            public void OnHitEnter(in HitEvent evt) {
                if (evt.CustomData is Blast blast) {
                    WeaponHitUseCase.Hit(EnemyId, blast.Pulse);
                    return;
                }

                var bullet = (Bullet)evt.CustomData;
                var distance = (evt.ContactPoint - bullet.Start).sqrMagnitude;
                if (distance < bullet.Distance) {
                    bullet.Distance = distance;
                    bullet.EnemyId = EnemyId;
                    bullet.Point = evt.ContactPoint;
                    bullet.Normal = evt.ContactNormal;
                }
            }

            /// <inheritdoc/>
            public void OnHitStay(in HitEvent evt) {
            }

            /// <inheritdoc/>
            public void OnHitExit(in HitEvent evt) {
            }
        }

        private readonly WeaponHitUseCase _weaponHitUseCase;
        private readonly HitDetectionEngine _hitDetectionEngine = new(4.0f);
        private readonly Dictionary<int, Receiver> _receivers = new();
        private readonly List<Bullet> _bullets = new();
        private readonly List<int> _blastIds = new();
        private readonly RaycastHit[] _hits = new RaycastHit[32];
        private readonly IDisposable _detectionRegistration;

        /// <summary>
        /// 弾が移動した後の接触検出を登録する
        /// </summary>
        /// <param name="scheduler">セッションの更新先</param>
        /// <param name="weaponHitUseCase">接触通知先</param>
        public WeaponSensorGateway(UpdateScheduler scheduler, WeaponHitUseCase weaponHitUseCase) {
            _weaponHitUseCase = weaponHitUseCase;
            _detectionRegistration = scheduler.RegisterLateUpdate(LateUpdateOrder.EventReceiver, Detect);
        }

        /// <inheritdoc/>
        public void RegisterEnemy(int enemyId, Transform body) {
            var collider = body.GetComponent<SphereReceiveCollider>();
            if (collider == null || collider.Radius <= 0.0f) {
                throw new InvalidOperationException($"敵機の受け判定が不正です。{body.name}");
            }

            var receiver = new Receiver { EnemyId = enemyId, Collider = collider, WeaponHitUseCase = _weaponHitUseCase };
            _receivers.Add(enemyId, receiver);
            receiver.ReceiveId = _hitDetectionEngine.RegisterReceive(collider, receiver);
        }

        /// <inheritdoc/>
        public void UnregisterEnemy(int enemyId) {
            if (_receivers.Remove(enemyId, out var receiver)) {
                _hitDetectionEngine.UnregisterReceive(receiver.ReceiveId);
            }
        }

        /// <inheritdoc/>
        public (Ray Ray, float Distance, RaycastHit? Obstacle) GetShotPath(Vector3 muzzle, Ray aim, Transform owner) {
            var target = FindAimPoint(aim, owner);
            var ray = new Ray(muzzle, target - muzzle);
            var (distance, obstacle) = Vector3.Dot(ray.direction, aim.direction) > 0.0f
                ? MeasureRange(ray, owner)
                : (0.0f, null);
            return (ray, distance, obstacle);
        }

        /// <inheritdoc/>
        public (int? TargetId, float Distance) FindBeamTarget(Ray path, float range) {
            int? targetId = null;
            var nearest = range;
            foreach (var receiver in _receivers.Values) {
                var offset = receiver.Collider.Center - path.origin;
                var depth = Vector3.Dot(offset, path.direction);
                var radius = receiver.Collider.Radius;
                var discriminant = radius * radius - (offset - depth * path.direction).sqrMagnitude;
                if (discriminant < 0) {
                    continue;
                }

                var halfChord = Mathf.Sqrt(discriminant);
                var distance = Mathf.Max(0, depth - halfChord);
                if (depth + halfChord >= 0 && distance < nearest) {
                    nearest = distance;
                    targetId = receiver.EnemyId;
                }
            }

            return (targetId, nearest);
        }

        /// <inheritdoc/>
        public void RegisterProjectile(IProjectileHandle handle, float blastRadius, RaycastHit? obstacle) {
            var bullet = new Bullet { Start = handle.Position, Handle = handle, BlastRadius = blastRadius, Obstacle = obstacle };
            bullet.HitId = _hitDetectionEngine.RegisterHit(bullet, customData: bullet);
            _bullets.Add(bullet);
        }

        /// <inheritdoc/>
        public void Pulse(Vector3 center, float radius) => RegisterBlast(center, radius, true);

        /// <inheritdoc/>
        public void ClearEnemies() {
            foreach (var receiver in _receivers.Values) {
                _hitDetectionEngine.UnregisterReceive(receiver.ReceiveId);
            }
            _receivers.Clear();
        }

        /// <inheritdoc/>
        public void ClearAttacks() {
            foreach (var bullet in _bullets) {
                _hitDetectionEngine.UnregisterHit(bullet.HitId);
            }
            _bullets.Clear();
            ClearBlasts();
        }

        /// <inheritdoc/>
        public void Dispose() {
            _detectionRegistration.Dispose();
            ClearAttacks();
            ClearEnemies();
            _hitDetectionEngine.Dispose();
        }

        /// <summary>
        /// 照準補正は発射方向にのみ適用する
        /// </summary>
        /// <param name="aim">照準</param>
        /// <param name="owner">発射元</param>
        private Vector3 FindAimPoint(Ray aim, Transform owner) {
            var (range, _) = MeasureRange(aim, owner);
            var target = aim.GetPoint(range);
            var best = float.PositiveInfinity;
            foreach (var receiver in _receivers.Values) {
                var center = receiver.Collider.Center;
                var depth = Vector3.Dot(center - aim.origin, aim.direction);
                if (depth <= 0.0f || depth > range) {
                    continue;
                }

                var distance = Vector3.Distance(center, aim.GetPoint(depth)) - receiver.Collider.Radius;
                var cost = Mathf.Max(0.0f, distance) + depth * 0.017f;
                if (distance < depth * 0.08f && cost < best) {
                    best = cost;
                    target = center;
                }
            }
            return target;
        }

        /// <summary>
        /// 発射元を除いた遮蔽物までの距離を求める
        /// </summary>
        /// <param name="ray">照準または銃口からの射線</param>
        /// <param name="owner">発射元</param>
        private (float Distance, RaycastHit? Obstacle) MeasureRange(Ray ray, Transform owner) {
            var nearest = Range;
            RaycastHit? obstacle = null;
            var layers = Physics.DefaultRaycastLayers & ~(1 << LayerUtility.GetLayer(LayerType.BeamTarget));
            var count = Physics.RaycastNonAlloc(ray, _hits, nearest, layers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++) {
                var hit = _hits[i];
                if (hit.distance < nearest && !hit.collider.transform.IsChildOf(owner)) {
                    nearest = hit.distance;
                    obstacle = hit;
                }
            }
            return (nearest, obstacle);
        }

        /// <summary>
        /// 最終区間まで検査し、判定の列挙が完了してから接触を通知する
        /// </summary>
        private void Detect() {
            if (Time.timeScale == 0.0f || (_bullets.Count == 0 && _blastIds.Count == 0)) {
                return;
            }

            _hitDetectionEngine.Update();
            ClearBlasts();
            for (var i = _bullets.Count - 1; i >= 0; i--) {
                var bullet = _bullets[i];
                var obstacle = bullet.Obstacle;
                var reachedObstacle = obstacle.HasValue &&
                    (bullet.End - obstacle.Value.point).sqrMagnitude <= ObstacleArrivalToleranceSquared;
                if (!bullet.EnemyId.HasValue && !reachedObstacle && !bullet.Handle.IsDone) {
                    bullet.Start = bullet.End;
                    continue;
                }

                _hitDetectionEngine.UnregisterHit(bullet.HitId);
                _bullets.RemoveAt(i);
                if (bullet.EnemyId is not int enemyId) {
                    if (reachedObstacle) {
                        var hit = obstacle.Value;
                        bullet.Handle.Hit(hit.point, hit.normal);
                    }

                    continue;
                }

                var radius = _weaponHitUseCase.OnProjectileHit(bullet.Handle, enemyId, bullet.Point, bullet.Normal, bullet.BlastRadius);
                if (radius > 0.0f) {
                    RegisterBlast(bullet.Point, radius, false);
                }
            }

            if (_blastIds.Count > 0) {
                _hitDetectionEngine.Update();
                ClearBlasts();
            }
        }

        /// <summary>
        /// 次の判定で使用する球を登録する
        /// </summary>
        /// <param name="center">発動位置</param>
        /// <param name="radius">有効半径</param>
        /// <param name="pulse">パルス判定か</param>
        private void RegisterBlast(Vector3 center, float radius, bool pulse) {
            var blast = new Blast { Center = center, Radius = radius, Pulse = pulse };
            _blastIds.Add(_hitDetectionEngine.RegisterHit(blast, customData: blast));
        }

        /// <summary>
        /// 単発の範囲判定を解除する
        /// </summary>
        private void ClearBlasts() {
            foreach (var id in _blastIds) {
                _hitDetectionEngine.UnregisterHit(id);
            }
            _blastIds.Clear();
        }
    }
}
