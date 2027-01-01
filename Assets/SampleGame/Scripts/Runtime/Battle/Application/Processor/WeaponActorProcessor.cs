using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 主武器の装着、発射に伴う表示と判定、戦闘終了時の解除をまとめる
    /// </summary>
    internal sealed class WeaponActorProcessor {
        private readonly IWeaponActorCoordinator _weaponActorCoordinator;
        private readonly IWeaponSensorGateway _weaponSensorGateway;
        private readonly IProjectileViewPort _projectileViewPort;
        private Ray _beamPath;
        private float _beamRange;

        /// <summary>
        /// 主武器、判定、飛翔体の操作先を受け取る
        /// </summary>
        /// <param name="weaponActorCoordinator">主武器の管理先</param>
        /// <param name="weaponSensorGateway">武器の接触判定</param>
        /// <param name="projectileViewPort">飛翔体の表示先</param>
        public WeaponActorProcessor(IWeaponActorCoordinator weaponActorCoordinator, IWeaponSensorGateway weaponSensorGateway, IProjectileViewPort projectileViewPort) {
            _weaponActorCoordinator = weaponActorCoordinator;
            _weaponSensorGateway = weaponSensorGateway;
            _projectileViewPort = projectileViewPort;
        }

        /// <summary>
        /// 装備者の主武器を生成し、手元に取り付ける
        /// </summary>
        /// <param name="ownerId">装備者 ID</param>
        /// <param name="weapon">装備する主武器</param>
        /// <param name="player">装備者のルート</param>
        /// <param name="cancellationToken">中断トークン</param>
        public async UniTask EquipAsync(string ownerId, IBattleWeaponMaster weapon, Transform player, CancellationToken cancellationToken) {
            await _weaponActorCoordinator.CreateAsync(ownerId, weapon.AssetKey, weapon.DataKey, cancellationToken);
            if (!_weaponActorCoordinator.TryGetWeaponViewPort(ownerId, out var viewPort)) {
                throw new InvalidOperationException($"装備する武器の表示先がありません。{ownerId}");
            }

            viewPort.Equip(player);
        }

        /// <summary>
        /// 判定と表示に使う射線を一度だけ求める
        /// </summary>
        /// <param name="ownerId">装備者 ID</param>
        /// <param name="owner">発射元</param>
        /// <param name="aim">照準</param>
        /// <param name="range">武器の射程</param>
        public int? FindBeamTarget(string ownerId, Transform owner, Ray aim, float range) {
            _beamRange = 0.0f;
            if (_weaponActorCoordinator.TryGetWeaponViewPort(ownerId, out var viewPort)) {
                var (path, distance, _) = _weaponSensorGateway.GetShotPath(viewPort.Muzzle, aim, owner);
                _beamPath = path;
                _beamRange = distance > 0.0f ? range : 0.0f;
                return _weaponSensorGateway.FindBeamTarget(path, Mathf.Min(distance, range)).TargetId;
            }

            return null;
        }

        /// <summary>
        /// 武器の表示と射撃を同じ銃口位置で処理する
        /// </summary>
        /// <param name="ownerId">装備者 ID</param>
        /// <param name="state">武器の使用結果</param>
        /// <param name="player">発射元</param>
        /// <param name="aim">カメラの照準</param>
        /// <param name="wasReloading">前回の装填状態</param>
        public void Present(string ownerId, IBattleState state, IPlayerActorViewPort player, Ray aim, bool wasReloading) {
            if (!_weaponActorCoordinator.TryGetWeaponViewPort(ownerId, out var viewPort) ||
                !_weaponActorCoordinator.TryGetWeaponViewModelPort(ownerId, out var viewModelPort)) {
                return;
            }

            var weapon = state.Roster.Weapon;
            var body = player.GetBodyTransform();
            if (wasReloading && state.Reload <= 0.0f) {
                player.EndReload();
            }

            viewModelPort.SetBodyActive(!state.IsDodging);
            if (state.Beaming && _beamRange > 0) {
                _projectileViewPort.ShowBeam(ownerId, viewPort.BulletPrefab, _beamPath, _beamRange);
            }
            else {
                _projectileViewPort.HideBeam(ownerId);
            }
            if (state.IsDodging) {
                viewPort.SetBeamActive(false);
                return;
            }

            if (state.Fired) {
                player.Shoot();
            }

            if (!wasReloading && state.Reload > 0.0f) {
                player.Reload(weapon.ReloadDuration);
            }

            viewPort.SetAim(aim.direction, state.Reload / weapon.ReloadDuration);
            viewPort.SetBeamActive(state.Beaming);
            if (state.Fired) {
                var muzzle = viewPort.Fire();
                var (ray, distance, obstacle) = _weaponSensorGateway.GetShotPath(muzzle, aim, body);
                distance = Mathf.Min(distance, weapon.Range);
                if (distance > 0.0f) {
                    var projectile = _projectileViewPort.Play(viewPort.BulletPrefab, ray, distance);
                    var reachableObstacle = obstacle is RaycastHit hit && hit.distance <= distance ? hit : (RaycastHit?)null;
                    _weaponSensorGateway.RegisterProjectile(projectile, weapon.BlastRadius, reachableObstacle);
                }
            }

            if (state.Discharged) {
                _weaponSensorGateway.Pulse(body.position, state.PulseRadius);
            }
        }

        /// <summary>
        /// 判定を解除し、武器と弾の表示を停止する
        /// </summary>
        /// <param name="ownerId">装備者 ID</param>
        public void Hide(string ownerId) {
            _weaponSensorGateway.ClearAttacks();
            _projectileViewPort.StopAll();
            if (ownerId != null && _weaponActorCoordinator.TryGetWeaponViewPort(ownerId, out var viewPort)) {
                viewPort.SetBeamActive(false);
            }

            if (ownerId != null && _weaponActorCoordinator.TryGetWeaponViewModelPort(ownerId, out var viewModelPort)) {
                viewModelPort.SetBodyActive(false);
            }
        }
    }
}
