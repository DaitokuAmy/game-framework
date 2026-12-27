using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 出撃準備で選択できるミッションの定義
    /// </summary>
    [CreateAssetMenu(fileName = "dat_gameplay_battle_mission_table", menuName = "SampleGame/Table/Battle Mission")]
    public sealed class BattleMissionTableData : ScriptableTableData<string, BattleMissionTableData.Record> {
        /// <summary>
        /// ミッション選択に表示する情報
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattleMissionMaster {
            [SerializeField, Tooltip("ミッションの固定 ID")]
            private string _id;
            [SerializeField, Tooltip("ミッションの表示名")]
            private string _name;
            [SerializeField, TextArea, Tooltip("作戦の説明")]
            private string _description;
            [SerializeField, Tooltip("サムネイルのアセットキー")]
            private string _thumbnailAssetKey;
            [SerializeField, Tooltip("出撃先の BattleStage マスター ID")]
            private string _battleStageId;
            [SerializeField, Tooltip("突撃機の BattleEnemy ID")]
            private string _strikerBattleEnemyId;
            [SerializeField, Tooltip("狙撃機の BattleEnemy ID")]
            private string _sniperBattleEnemyId;
            [SerializeField, Tooltip("指揮機の BattleEnemy ID")]
            private string _commanderBattleEnemyId;
            [SerializeField, Min(1), Tooltip("第一波の機数")]
            private int _initialCount = 8;
            [SerializeField, Min(2), Tooltip("狙撃機を投入する間隔（機数）")]
            private int _sniperInterval = 5;
            [SerializeField, Min(0.0f), Tooltip("接近時に上乗せする飛行高度")]
            private float _approachHeight;

            /// <inheritdoc/>
            string ITableRecord<string>.Id => _id;
            /// <inheritdoc/>
            string IBattleMissionMaster.Id => _id;
            /// <inheritdoc/>
            string IBattleMissionMaster.Name => _name;
            /// <inheritdoc/>
            string IBattleMissionMaster.Description => _description;
            /// <inheritdoc/>
            string IBattleMissionMaster.ThumbnailAssetKey => _thumbnailAssetKey;
            /// <inheritdoc/>
            string IBattleMissionMaster.BattleStageId => _battleStageId;
            /// <inheritdoc/>
            string IBattleMissionMaster.StrikerBattleEnemyId => _strikerBattleEnemyId;
            /// <inheritdoc/>
            string IBattleMissionMaster.SniperBattleEnemyId => _sniperBattleEnemyId;
            /// <inheritdoc/>
            string IBattleMissionMaster.CommanderBattleEnemyId => _commanderBattleEnemyId;
            /// <inheritdoc/>
            int IBattleMissionMaster.InitialCount => _initialCount;
            /// <inheritdoc/>
            int IBattleMissionMaster.SniperInterval => _sniperInterval;
            /// <inheritdoc/>
            float IBattleMissionMaster.ApproachHeight => _approachHeight;
        }
    }
}
