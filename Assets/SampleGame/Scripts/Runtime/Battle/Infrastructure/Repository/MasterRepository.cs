using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.AssetSystem;
using SampleGame.Battle.Application;
using SampleGame.Core;
using SampleGame.Game.Infrastructure;
using SampleGame.Infrastructure;
using UnityEngine;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// バトルセッションで使うミッション、ステージ、プレイヤーのマスターを保持する
    /// </summary>
    public sealed class MasterRepository : IMasterRepository, IDisposable {
        private readonly SimpleAssetStorage _storage = new(AssetUtility.CreateAssetLoaders());
        private BattleMissionTableData _battleMissionTable;
        private BattleStageTableData _battleStageTable;
        private BattlePlayerTableData _battlePlayerTable;
        private BattleLoadoutTableData _battleLoadoutTable;
        private BattleMachineGunTableData _battleMachineGunTable;
        private BattleLaserTableData _battleLaserTable;
        private BattleEnemyTableData _battleEnemyTable;

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            _battleMissionTable = null;
            _battleStageTable = null;
            _battlePlayerTable = null;
            _battleLoadoutTable = null;
            _battleMachineGunTable = null;
            _battleLaserTable = null;
            _battleEnemyTable = null;
            _storage.Dispose();
        }

        /// <inheritdoc/>
        async UniTask IMasterRepository.LoadAsync(CancellationToken cancellationToken) {
            var (battleMissionTable, battleStageTable, battlePlayerTable, battleLoadoutTable, battleMachineGunTable, battleLaserTable, battleEnemyTable) = await UniTask.WhenAll(
                LoadTableAsync<BattleMissionTableData>("battle_mission", cancellationToken),
                LoadTableAsync<BattleStageTableData>("battle_stage", cancellationToken),
                LoadTableAsync<BattlePlayerTableData>("battle_player", cancellationToken),
                LoadTableAsync<BattleLoadoutTableData>("battle_loadout", cancellationToken),
                LoadTableAsync<BattleMachineGunTableData>("battle_machine_gun", cancellationToken),
                LoadTableAsync<BattleLaserTableData>("battle_laser", cancellationToken),
                LoadTableAsync<BattleEnemyTableData>("battle_enemy", cancellationToken));

            cancellationToken.ThrowIfCancellationRequested();
            _battleMissionTable = battleMissionTable;
            _battleStageTable = battleStageTable;
            _battlePlayerTable = battlePlayerTable;
            _battleLoadoutTable = battleLoadoutTable;
            _battleMachineGunTable = battleMachineGunTable;
            _battleLaserTable = battleLaserTable;
            _battleEnemyTable = battleEnemyTable;
        }

        /// <inheritdoc/>
        IBattleMissionMaster IMasterRepository.FindBattleMission(string missionId) => _battleMissionTable?.FindById(missionId);

        /// <inheritdoc/>
        IBattleStageMaster IMasterRepository.FindBattleStage(string battleStageId) => _battleStageTable?.FindById(battleStageId);

        /// <inheritdoc/>
        IBattlePlayerMaster IMasterRepository.FindBattlePlayer(string playerId) => _battlePlayerTable?.FindById(playerId);

        /// <inheritdoc/>
        IBattleLoadoutMaster IMasterRepository.FindBattleLoadout(string id) => _battleLoadoutTable?.FindById(id);

        /// <inheritdoc/>
        IBattleWeaponMaster IMasterRepository.FindBattleWeapon(string id) {
            var gun = _battleMachineGunTable?.FindById(id);
            var laser = _battleLaserTable?.FindById(id);
            return gun != null && laser != null ? null : (IBattleWeaponMaster)gun ?? laser;
        }

        /// <inheritdoc/>
        EquipmentSnapshot IMasterRepository.FindBaseEquipment(string id) {
            var weapon = ((IMasterRepository)this).FindBattleWeapon(id);
            if (weapon == null) {
                return null;
            }

            var catalog = new[] { weapon }.CreateCatalog();
            return catalog.TryApplyProgress(id, default, out var equipment) ? equipment : null;
        }

        /// <inheritdoc/>
        IBattleEnemyMaster IMasterRepository.FindBattleEnemy(string id) => _battleEnemyTable?.FindById(id);

        /// <summary>
        /// 指定されたキーのマスターテーブルを読み込む
        /// </summary>
        /// <typeparam name="TTable">読み込むテーブルの型</typeparam>
        /// <param name="assetKey">テーブルのアセットキー</param>
        /// <param name="cancellationToken">読み込みを中止するトークン</param>
        private async UniTask<TTable> LoadTableAsync<TTable>(string assetKey, CancellationToken cancellationToken) where TTable : ScriptableObject {
            cancellationToken.ThrowIfCancellationRequested();
            var request = new TableDataRequest<TTable>(assetKey);
            var table = await _storage.LoadAsync<TTable>(request.Address, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (table == null) {
                throw new InvalidOperationException($"マスターテーブルを読み込めませんでした: {request.Address}");
            }

            return table;
        }
    }
}
