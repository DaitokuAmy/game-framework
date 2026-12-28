using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// バトルで使用するステージの定義
    /// </summary>
    [TableSchema("battle-stage")]
    public sealed class BattleStageTableData : ScriptableTableData<string, BattleStageTableData.Record> {
        /// <summary>
        /// ステージ ID とアセットキーの対応
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattleStageMaster {
            /// <summary>ミッションが参照するステージ ID</summary>
            [Tooltip("ミッションが参照するステージ ID")]
            public string id;
            /// <summary>Stage Actor を解決するアセットキー</summary>
            [Tooltip("Stage Actor を解決するアセットキー")]
            public string assetKey;
            /// <summary>将来使用するデータキー</summary>
            [Tooltip("将来使用するデータキー")]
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
