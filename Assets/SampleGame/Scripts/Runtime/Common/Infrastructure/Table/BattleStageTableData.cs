using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// バトルで使用するステージの定義
    /// </summary>
    [CreateAssetMenu(fileName = "dat_gameplay_battle_stage_table", menuName = "SampleGame/Table/Battle Stage")]
    public sealed class BattleStageTableData : ScriptableTableData<string, BattleStageTableData.Record> {
        /// <summary>
        /// ステージ ID とアセットキーの対応
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattleStageMaster {
            [SerializeField, Tooltip("ミッションが参照するステージ ID")]
            private string _id;
            [SerializeField, Tooltip("Stage Actor を解決するアセットキー")]
            private string _assetKey;
            [SerializeField, Tooltip("将来使用するデータキー")]
            private string _dataKey;
            [SerializeField, Tooltip("基地の床を描画する")]
            private bool _hasDeck;

            /// <inheritdoc/>
            public string Id => _id;
            /// <inheritdoc/>
            public string AssetKey => _assetKey;
            /// <inheritdoc/>
            public string DataKey => _dataKey;
            /// <inheritdoc/>
            public bool HasDeck => _hasDeck;
        }
    }
}
