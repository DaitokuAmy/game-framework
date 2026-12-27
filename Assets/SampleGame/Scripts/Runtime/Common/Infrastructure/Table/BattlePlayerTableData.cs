using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// バトルで使用するプレイヤーキャラクターのマスターテーブル
    /// </summary>
    [CreateAssetMenu(fileName = "dat_gameplay_battle_player_table", menuName = "SampleGame/Table/Battle Player")]
    public sealed class BattlePlayerTableData : ScriptableTableData<string, BattlePlayerTableData.Record> {
        /// <summary>
        /// プレイヤー ID と表示に使用するアセットの対応
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattlePlayerMaster {
            [SerializeField, Tooltip("プレイヤーマスターの ID")]
            private string _id;
            [SerializeField, Tooltip("キャラクター Prefab のアセットキー")]
            private string _assetKey;
            [SerializeField, Tooltip("キャラクター ActorData のデータキー")]
            private string _dataKey;

            /// <inheritdoc/>
            public string Id => _id;
            /// <inheritdoc/>
            public string AssetKey => _assetKey;
            /// <inheritdoc/>
            public string DataKey => _dataKey;
        }
    }
}
