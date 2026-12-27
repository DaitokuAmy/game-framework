using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Core;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 敵機の出現と退場に合わせて表示と受け判定を揃える
    /// </summary>
    internal sealed class EnemyActorProcessor {
        private readonly IEnemyActorCoordinator _enemyActorCoordinator;
        private readonly IWeaponSensorGateway _weaponSensorGateway;

        /// <summary>
        /// 敵機の管理先と受け判定の登録先を受け取る
        /// </summary>
        /// <param name="enemyActorCoordinator">敵機の管理先</param>
        /// <param name="weaponSensorGateway">武器の接触判定</param>
        public EnemyActorProcessor(IEnemyActorCoordinator enemyActorCoordinator, IWeaponSensorGateway weaponSensorGateway) {
            _enemyActorCoordinator = enemyActorCoordinator;
            _weaponSensorGateway = weaponSensorGateway;
        }

        /// <summary>
        /// 機種ごとの生成元を読み込み、敵機の管理先に登録する
        /// </summary>
        /// <param name="actorAssetRepository">敵機のアセット取得先</param>
        /// <param name="enemy">出撃する敵機の定義</param>
        /// <param name="cancellationToken">中断トークン</param>
        public async UniTask PrepareAsync(IActorAssetRepository actorAssetRepository, IBattleEnemyMaster enemy, CancellationToken cancellationToken) {
            var prefab = await actorAssetRepository.LoadEnemyPrefabAsync(new EnemyPrefabAssetRequest(enemy.AssetKey), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (prefab == null) {
                throw new InvalidOperationException($"敵機の Prefab がありません。{enemy.AssetKey}");
            }

            _enemyActorCoordinator.RegisterPrefab(enemy.AssetKey, prefab);
        }

        /// <summary>
        /// 個体を更新し、退場時は判定解除後に機体を返却する
        /// </summary>
        /// <param name="state">防衛状況</param>
        /// <param name="player">プレイヤーの位置</param>
        public void Present(IDefenseState state, Vector3 player) {
            for (var i = 0; i < state.RemovedEnemyIds.Count; i++) {
                var id = state.RemovedEnemyIds[i];
                _weaponSensorGateway.UnregisterEnemy(id);
                _enemyActorCoordinator.Delete(id);
            }

            var relay = new Vector3(state.Relay.X, state.Relay.Y, state.Relay.Z);
            for (var i = 0; i < state.Enemies.Count; i++) {
                var enemy = state.Enemies[i];
                if (!_enemyActorCoordinator.TryGetEnemyViewPort(enemy.Id, out var viewPort)) {
                    viewPort = _enemyActorCoordinator.Create(enemy.Id, state.Roster.GetEnemy(enemy.Type).AssetKey);
                    _weaponSensorGateway.RegisterEnemy(enemy.Id, viewPort.GetBodyTransform());
                }

                viewPort.Present(enemy, enemy.Type == DroneType.Striker ? relay : player);
            }
        }

        /// <summary>
        /// 防衛戦の終了時に全機体を返却する
        /// </summary>
        public void Hide() {
            _weaponSensorGateway.ClearEnemies();
            _enemyActorCoordinator.DeleteAll();
        }
    }
}
