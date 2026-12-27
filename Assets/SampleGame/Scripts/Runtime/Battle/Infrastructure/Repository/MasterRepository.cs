using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.AssetSystem;
using SampleGame.Battle.Application;
using SampleGame.Core;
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

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            _battleMissionTable = null;
            _battleStageTable = null;
            _battlePlayerTable = null;
            _storage.Dispose();
        }

        /// <inheritdoc/>
        async UniTask IMasterRepository.LoadAsync(CancellationToken cancellationToken) {
            var (battleMissionTable, battleStageTable, battlePlayerTable) = await UniTask.WhenAll(
                LoadTableAsync<BattleMissionTableData>("battle_mission", cancellationToken),
                LoadTableAsync<BattleStageTableData>("battle_stage", cancellationToken),
                LoadTableAsync<BattlePlayerTableData>("battle_player", cancellationToken));

            cancellationToken.ThrowIfCancellationRequested();
            _battleMissionTable = battleMissionTable;
            _battleStageTable = battleStageTable;
            _battlePlayerTable = battlePlayerTable;
        }

        /// <inheritdoc/>
        IBattleMissionMaster IMasterRepository.FindBattleMission(string missionId) => _battleMissionTable?.FindById(missionId);

        /// <inheritdoc/>
        IBattleStageMaster IMasterRepository.FindBattleStage(string battleStageId) => _battleStageTable?.FindById(battleStageId);

        /// <inheritdoc/>
        IBattlePlayerMaster IMasterRepository.FindBattlePlayer(string playerId) => _battlePlayerTable?.FindById(playerId);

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
