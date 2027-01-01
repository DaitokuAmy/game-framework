using System;
using GameFramework;
using SampleGame.Core;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 武器 ID ごとの照射性能
    /// </summary>
    [TableSchema("battle-laser")]
    public sealed class BattleLaserTableData : ScriptableTableData<string, BattleLaserTableData.Record> {
        /// <summary>
        /// レーザーの容量と命中設定
        /// </summary>
        [Serializable]
        public sealed class Record : BattleWeaponRecord, IBattleLaserMaster {
            /// <summary>エネルギー容量</summary>
            public float capacity;
            /// <summary>毎秒消費量</summary>
            public float consumption;
            /// <summary>秒間ダメージ</summary>
            public float damagePerSecond;
            /// <summary>命中間隔（秒）</summary>
            public float interval;

            /// <inheritdoc/>
            public override bool IsLaser => true;
            /// <inheritdoc/>
            public float Capacity => capacity;
            /// <inheritdoc/>
            public float Consumption => consumption;
            /// <inheritdoc/>
            public float DamagePerSecond => damagePerSecond;
            /// <inheritdoc/>
            public float Interval => interval;
        }
    }
}
