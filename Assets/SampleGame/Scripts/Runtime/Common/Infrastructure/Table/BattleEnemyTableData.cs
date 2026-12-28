using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 敵機のマスターテーブル
    /// </summary>
    [TableSchema("battle-enemy")]
    public sealed class BattleEnemyTableData : ScriptableTableData<string, BattleEnemyTableData.Record> {
        /// <summary>
        /// 敵機の定義
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattleEnemyMaster {
            /// <summary>敵機マスターの ID</summary>
            [Tooltip("敵機マスターの ID")]
            public string id;
            /// <summary>敵機 Prefab のアセットキー</summary>
            [Tooltip("敵機 Prefab のアセットキー")]
            public string assetKey;
            /// <summary>補正前の耐久値</summary>
            [Tooltip("補正前の耐久値")]
            public int health;
            /// <summary>補正前の撃破点</summary>
            [Tooltip("補正前の撃破点")]
            public int score;

            /// <inheritdoc/>
            public string Id => id;
            /// <inheritdoc/>
            public string AssetKey => assetKey;
            /// <inheritdoc/>
            public int Health => health;
            /// <inheritdoc/>
            public int Score => score;
        }
    }
}
