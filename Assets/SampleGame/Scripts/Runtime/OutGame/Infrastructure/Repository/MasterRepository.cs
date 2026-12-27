using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.AssetSystem;
using SampleGame.Core;
using SampleGame.Infrastructure;
using SampleGame.OutGame.Application;
using UnityEngine;

namespace SampleGame.OutGame.Infrastructure {
    /// <summary>
    /// 出撃準備セッションで使うマスターテーブルを保持する
    /// </summary>
    public sealed class MasterRepository : IMasterRepository, IDisposable {
        private readonly SimpleAssetStorage _storage = new(AssetUtility.CreateAssetLoaders());
        private BattleMissionTableData _battleMissionTable;
        private BattleLoadoutTableData _battleLoadoutTable;
        private BattleWeaponTableData _battleWeaponTable;

        /// <inheritdoc/>
        IReadOnlyList<IBattleMissionMaster> IMasterRepository.BattleMissions =>
            _battleMissionTable != null ? _battleMissionTable.Records : Array.Empty<IBattleMissionMaster>();

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            _battleMissionTable = null;
            _battleLoadoutTable = null;
            _battleWeaponTable = null;
            _storage.Dispose();
        }

        /// <inheritdoc/>
        UniTask IMasterRepository.LoadAsync(CancellationToken cancellationToken) =>
            UniTask.WhenAll(
                LoadTableAsync<BattleMissionTableData>("battle_mission", table => _battleMissionTable = table, cancellationToken),
                LoadTableAsync<BattleLoadoutTableData>("battle_loadout", table => _battleLoadoutTable = table, cancellationToken),
                LoadTableAsync<BattleWeaponTableData>("battle_weapon", table => _battleWeaponTable = table, cancellationToken));

        /// <inheritdoc/>
        IBattleLoadoutMaster IMasterRepository.FindBattleLoadout(SortieRole role) => _battleLoadoutTable?.FindByRole(role);

        /// <inheritdoc/>
        IBattleWeaponMaster IMasterRepository.FindBattleWeapon(string id) => _battleWeaponTable?.FindById(id);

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
