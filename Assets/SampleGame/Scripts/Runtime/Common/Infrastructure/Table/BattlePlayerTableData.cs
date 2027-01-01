using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// バトルで使用するプレイヤーキャラクターのマスターテーブル
    /// </summary>
    [TableSchema("battle-player")]
    public sealed class BattlePlayerTableData : ScriptableTableData<string, BattlePlayerTableData.Record> {
        /// <summary>
        /// プレイヤー ID と表示に使用するアセットの対応
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattlePlayerMaster {
            /// <summary>プレイヤーマスターの ID</summary>
            [Tooltip("プレイヤーマスターの ID")]
            public string id;
            /// <summary>キャラクター Prefab のアセットキー</summary>
            [Tooltip("キャラクター Prefab のアセットキー")]
            public string assetKey;
            /// <summary>キャラクター ActorData のデータキー</summary>
            [Tooltip("キャラクター ActorData のデータキー")]
            public string dataKey;

            /// <inheritdoc/>
            public string Id => id;
            /// <inheritdoc/>
            public string AssetKey => assetKey;
            /// <inheritdoc/>
            public string DataKey => dataKey;
        }
    }
}
