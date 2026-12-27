using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 敵機のマスターテーブル
    /// </summary>
    [CreateAssetMenu(fileName = "dat_gameplay_battle_enemy_table", menuName = "SampleGame/Table/Battle Enemy")]
    public sealed class BattleEnemyTableData : ScriptableTableData<string, BattleEnemyTableData.Record> {
        /// <summary>
        /// 敵機の定義
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattleEnemyMaster {
            [SerializeField, Tooltip("敵機マスターの ID")]
            private string _id;
            [SerializeField, Tooltip("敵機 Prefab のアセットキー")]
            private string _assetKey;
            [SerializeField, Tooltip("補正前の耐久値")]
            private int _health;
            [SerializeField, Tooltip("補正前の撃破点")]
            private int _score;

            /// <inheritdoc/>
            public string Id => _id;
            /// <inheritdoc/>
            public string AssetKey => _assetKey;
            /// <inheritdoc/>
            public int Health => _health;
            /// <inheritdoc/>
            public int Score => _score;
        }
    }
}
