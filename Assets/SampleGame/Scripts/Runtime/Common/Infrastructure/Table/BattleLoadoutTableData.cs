using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 兵科別の標準装備のマスターテーブル
    /// </summary>
    [TableSchema("battle-loadout")]
    public sealed class BattleLoadoutTableData : ScriptableTableData<string, BattleLoadoutTableData.Record> {
        /// <summary>
        /// 兵科別の標準装備の定義
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattleLoadoutMaster {
            /// <summary>兵科別の標準装備マスターの ID</summary>
            [Tooltip("兵科別の標準装備マスターの ID")]
            public string id;
            /// <summary>装備を使う兵科</summary>
            [Tooltip("装備を使う兵科")]
            public SortieRole role;
            /// <summary>装甲の上限</summary>
            [Tooltip("装甲の上限")]
            public int armor;
            /// <summary>操作キャラクターの BattlePlayer ID</summary>
            [Tooltip("操作キャラクターの BattlePlayer ID")]
            public string battlePlayerId;

            /// <inheritdoc/>
            public string Id => id;
            /// <inheritdoc/>
            public SortieRole Role => role;
            /// <inheritdoc/>
            public int Armor => armor;
            /// <inheritdoc/>
            public string BattlePlayerId => battlePlayerId;
        }

        /// <summary>
        /// 兵科に指定された標準装備を取得する
        /// </summary>
        /// <param name="role">対象の兵科</param>
        public Record FindByRole(SortieRole role) {
            foreach (var record in Records) {
                if (record.Role == role) {
                    return record;
                }
            }

            return null;
        }
    }
}
