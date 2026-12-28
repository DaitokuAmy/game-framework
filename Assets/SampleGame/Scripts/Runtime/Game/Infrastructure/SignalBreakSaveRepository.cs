using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using SampleGame.Application;
using SampleGame.Core;
using UnityEngine;
using SampleGame.Game.Application;
using SampleGame.Game.Core;

namespace SampleGame.Game.Infrastructure {
    /// <summary>
    /// 1プレイ分の兵装と戦績を同じファイルに保存する
    /// </summary>
    public sealed class SignalBreakSaveRepository : ISignalBreakSaveRepository, IBattleRecordRepository, IDisposable {
        private const int SaveVersion = 1;
        private const string FileName = "SignalBreakSave";
        private const string LegacyFileName = "SignalBreakLoadout";
        private const string LegacyKey = "SignalBreak.Role";

        private readonly LocalSave _save = new();
        private SignalBreakSaveData _committed;
        private bool _writing;

        /// <inheritdoc/>
        int IBattleRecordRepository.Wins => Records.wins;
        /// <inheritdoc/>
        int IBattleRecordRepository.Kills => Records.kills;
        /// <inheritdoc/>
        int IBattleRecordRepository.BestScore => Records.bestScore;

        /// <summary>旧形式も含めた確定済みの戦績</summary>
        private SignalBreakSaveData.BattleRecords Records => _committed?.defenseRecords ?? new SignalBreakSaveData.BattleRecords {
            wins = PlayerPrefs.GetInt("SignalBreak.Wins"),
            kills = PlayerPrefs.GetInt("SignalBreak.Kills"),
            bestScore = PlayerPrefs.GetInt("SignalBreak.BestScore")
        };

        /// <inheritdoc/>
        public void Dispose() => _save.Dispose();

        /// <inheritdoc/>
        async UniTask<SaveLoadResultDto> ISignalBreakSaveRepository.LoadAsync(CancellationToken token) {
            var result = await _save.LoadWithResultAsync<SignalBreakSaveData>(FileName, token);
            if (result.Status == LocalSaveLoadStatus.NotFound) {
                var legacy = await _save.LoadWithResultAsync<LoadoutSaveData>(LegacyFileName, token);
                if (legacy.Status == LocalSaveLoadStatus.NotFound) {
                    return new SaveLoadResultDto(LoadStatus.Missing);
                }
                if (legacy.Status != LocalSaveLoadStatus.Success || !IsValidLoadout(legacy.Data)) {
                    return new SaveLoadResultDto(LoadStatus.Unreadable);
                }
                _committed = new SignalBreakSaveData { version = SaveVersion, loadout = legacy.Data };
                return new SaveLoadResultDto(LoadStatus.Loaded, legacy.Data);
            }

            var data = result.Data?.loadout;
            if (result.Status != LocalSaveLoadStatus.Success || result.Data?.version != SaveVersion || !IsValidLoadout(data)) {
                return new SaveLoadResultDto(LoadStatus.Unreadable);
            }

            _committed = result.Data;
            DeleteLegacyRole();
            return new SaveLoadResultDto(LoadStatus.Loaded, data);
        }

        /// <inheritdoc/>
        async UniTask<SaveOutcome> ISignalBreakSaveRepository.SaveAsync(LoadoutSaveData data, CancellationToken token) {
            if (_writing) {
                return SaveOutcome.Failed;
            }

            _writing = true;
            try {
                var candidate = new SignalBreakSaveData { version = SaveVersion, loadout = data, defenseRecords = Records };
                await _save.SaveAsync(candidate, FileName, token);
                _committed = candidate;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) {
                return SaveOutcome.Canceled;
            }
            catch (Exception exception) {
                DebugLog.Exception(exception);
                return SaveOutcome.Failed;
            }
            finally {
                _writing = false;
            }

            DeleteLegacyRole();
            return SaveOutcome.Succeeded;
        }

        /// <inheritdoc/>
        void IBattleRecordRepository.Record(bool won, int kills, int score) {
            if (_committed == null || _writing) {
                DebugLog.Warning("兵装の保存が確定していないため戦績を記録できません。");
                return;
            }

            var previous = Records;
            var candidate = new SignalBreakSaveData {
                version = SaveVersion,
                loadout = _committed.loadout,
                defenseRecords = new SignalBreakSaveData.BattleRecords {
                    wins = previous.wins + (won ? 1 : 0),
                    kills = previous.kills + kills,
                    bestScore = Math.Max(previous.bestScore, score)
                }
            };
            try {
                _save.Save(candidate, FileName);
                _committed = candidate;
                DeleteLegacyRole();
            }
            catch (Exception exception) {
                DebugLog.Exception(exception);
            }
        }

        /// <summary>
        /// 兵装データの形式と必須項目を検証する
        /// </summary>
        /// <param name="data">読み込んだ兵装データ</param>
        private static bool IsValidLoadout(LoadoutSaveData data) =>
            data != null && data.version == 1 && data.ownedWeaponIds != null && data.equipment != null && data.progress != null;

        /// <summary>
        /// 保存成功後に旧兵科だけを削除し、戦績を維持する
        /// </summary>
        private static void DeleteLegacyRole() {
            try {
                if (PlayerPrefs.HasKey(LegacyKey)) {
                    PlayerPrefs.DeleteKey(LegacyKey);
                    PlayerPrefs.Save();
                }
            }
            catch (Exception exception) {
                DebugLog.Exception(exception);
            }
        }
    }
}
