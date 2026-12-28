using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.AssetSystem;
using SampleGame.Core;
using SampleGame.Game.Infrastructure;
using SampleGame.Infrastructure;
using SampleGame.OutGame.Application;
using UnityEngine;
using SampleGame.Game.Core;

namespace SampleGame.OutGame.Infrastructure {
    /// <summary>
    /// 出撃準備セッションで使うマスターテーブルを保持する
    /// </summary>
    public sealed class MasterRepository : IMasterRepository, IDisposable {
        private readonly SimpleAssetStorage _storage = new(AssetUtility.CreateAssetLoaders());
        private BattleMissionTableData _battleMissionTable;
        private BattlePlayerTableData _battlePlayerTable;
        private BattleLoadoutTableData _battleLoadoutTable;
        private BattleLaserTableData _battleLaserTable;
        private BattleMachineGunTableData _battleMachineGunTable;

        /// <inheritdoc/>
        IReadOnlyList<IBattleMissionMaster> IMasterRepository.BattleMissions =>
            _battleMissionTable != null ? _battleMissionTable.Records : Array.Empty<IBattleMissionMaster>();

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            _battleMissionTable = null;
            _battlePlayerTable = null;
            _battleLoadoutTable = null;
            _battleLaserTable = null;
            _battleMachineGunTable = null;
            _storage.Dispose();
        }

        /// <inheritdoc/>
        UniTask IMasterRepository.LoadAsync(CancellationToken cancellationToken) =>
            UniTask.WhenAll(
                LoadTableAsync<BattleMissionTableData>("battle_mission", table => _battleMissionTable = table, cancellationToken),
                LoadTableAsync<BattlePlayerTableData>("battle_player", table => _battlePlayerTable = table, cancellationToken),
                LoadTableAsync<BattleLoadoutTableData>("battle_loadout", table => _battleLoadoutTable = table, cancellationToken),
                LoadTableAsync<BattleMachineGunTableData>("battle_machine_gun", table => _battleMachineGunTable = table, cancellationToken),
                LoadTableAsync<BattleLaserTableData>("battle_laser", table => _battleLaserTable = table, cancellationToken));

        /// <inheritdoc/>
        IBattleLoadoutMaster IMasterRepository.FindBattleLoadout(SortieRole role) => _battleLoadoutTable?.FindByRole(role);

        /// <inheritdoc/>
        IBattlePlayerMaster IMasterRepository.FindBattlePlayer(string id) => _battlePlayerTable?.FindById(id);

        /// <inheritdoc/>
        EquipmentCatalog IMasterRepository.GetEquipmentCatalog() =>
            _battleMachineGunTable.Records.Concat<IBattleWeaponMaster>(_battleLaserTable.Records).CreateCatalog();

        /// <summary>
        /// 指定されたキーのマスターテーブルを読み込み、取得できたテーブルを受け渡す
        /// </summary>
        /// <typeparam name="TTable">読み込むテーブルの型</typeparam>
        /// <param name="assetKey">テーブルのアセットキー</param>
        /// <param name="onLoaded">取得したテーブルを受け取る処理</param>
        /// <param name="cancellationToken">読み込みを中止するトークン</param>
        /// <exception cref="InvalidOperationException">テーブルを取得できなかった場合</exception>
        private async UniTask LoadTableAsync<TTable>(string assetKey, Action<TTable> onLoaded, CancellationToken cancellationToken)
            where TTable : ScriptableObject {
            cancellationToken.ThrowIfCancellationRequested();
            var request = new TableDataRequest<TTable>(assetKey);
            var table = await _storage.LoadAsync<TTable>(request.Address, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (table == null) {
                throw new InvalidOperationException($"マスターテーブルを読み込めませんでした: {request.Address}");
            }

            onLoaded(table);
        }
    }
}
