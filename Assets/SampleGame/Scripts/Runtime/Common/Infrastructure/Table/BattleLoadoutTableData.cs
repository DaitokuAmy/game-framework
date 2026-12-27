using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 兵科別の標準装備のマスターテーブル
    /// </summary>
    [CreateAssetMenu(fileName = "dat_gameplay_battle_loadout_table", menuName = "SampleGame/Table/Battle Loadout")]
    public sealed class BattleLoadoutTableData : ScriptableTableData<string, BattleLoadoutTableData.Record> {
        /// <summary>
        /// 兵科別の標準装備の定義
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattleLoadoutMaster {
            [SerializeField, Tooltip("兵科別の標準装備マスターの ID")]
            private string _id;
            [SerializeField, Tooltip("装備を使う兵科")]
            private SortieRole _role;
            [SerializeField, Tooltip("装甲の上限")]
            private int _armor;
            [SerializeField, Tooltip("主武器の BattleWeapon ID")]
            private string _battleWeaponId;

            /// <inheritdoc/>
            public string Id => _id;
            /// <inheritdoc/>
            public SortieRole Role => _role;
            /// <inheritdoc/>
            public int Armor => _armor;
            /// <inheritdoc/>
            public string BattleWeaponId => _battleWeaponId;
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
