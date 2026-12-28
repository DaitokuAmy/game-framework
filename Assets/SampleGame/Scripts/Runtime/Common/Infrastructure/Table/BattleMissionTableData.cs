using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 出撃準備で選択できるミッションの定義
    /// </summary>
    [TableSchema("battle-mission")]
    public sealed class BattleMissionTableData : ScriptableTableData<string, BattleMissionTableData.Record> {
        /// <summary>
        /// ミッション選択に表示する情報
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattleMissionMaster {
            /// <summary>ミッションの固定 ID</summary>
            [Tooltip("ミッションの固定 ID")]
            public string id;
            /// <summary>ミッションの表示名</summary>
            [Tooltip("ミッションの表示名")]
            public string name;
            /// <summary>作戦の説明</summary>
            [TextArea, Tooltip("作戦の説明")]
            public string description;
            /// <summary>サムネイルのアセットキー</summary>
            [Tooltip("サムネイルのアセットキー")]
            public string thumbnailAssetKey;
            /// <summary>出撃先の BattleStage マスター ID</summary>
            [Tooltip("出撃先の BattleStage マスター ID")]
            public string battleStageId;
            /// <summary>突撃機の BattleEnemy ID</summary>
            [Tooltip("突撃機の BattleEnemy ID")]
            public string strikerBattleEnemyId;
            /// <summary>狙撃機の BattleEnemy ID</summary>
            [Tooltip("狙撃機の BattleEnemy ID")]
            public string sniperBattleEnemyId;
            /// <summary>指揮機の BattleEnemy ID</summary>
            [Tooltip("指揮機の BattleEnemy ID")]
            public string commanderBattleEnemyId;
            /// <summary>第一波の機数</summary>
            [Min(1), Tooltip("第一波の機数")]
            public int initialCount = 8;
            /// <summary>狙撃機を投入する間隔（機数）</summary>
            [Min(2), Tooltip("狙撃機を投入する間隔（機数）")]
            public int sniperInterval = 5;
            /// <summary>接近時に上乗せする飛行高度</summary>
            [Min(0.0f), Tooltip("接近時に上乗せする飛行高度")]
            public float approachHeight;

            /// <inheritdoc/>
            string ITableRecord<string>.Id => id;
            /// <inheritdoc/>
            string IBattleMissionMaster.Id => id;
            /// <inheritdoc/>
            string IBattleMissionMaster.Name => name;
            /// <inheritdoc/>
            string IBattleMissionMaster.Description => description;
            /// <inheritdoc/>
            string IBattleMissionMaster.ThumbnailAssetKey => thumbnailAssetKey;
            /// <inheritdoc/>
            string IBattleMissionMaster.BattleStageId => battleStageId;
            /// <inheritdoc/>
            string IBattleMissionMaster.StrikerBattleEnemyId => strikerBattleEnemyId;
            /// <inheritdoc/>
            string IBattleMissionMaster.SniperBattleEnemyId => sniperBattleEnemyId;
            /// <inheritdoc/>
            string IBattleMissionMaster.CommanderBattleEnemyId => commanderBattleEnemyId;
            /// <inheritdoc/>
            int IBattleMissionMaster.InitialCount => initialCount;
            /// <inheritdoc/>
            int IBattleMissionMaster.SniperInterval => sniperInterval;
            /// <inheritdoc/>
            float IBattleMissionMaster.ApproachHeight => approachHeight;
        }
    }
}
