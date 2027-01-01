using System;
using GameFramework;
using SampleGame.Core;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 武器 ID ごとの実弾性能
    /// </summary>
    [TableSchema("battle-machine-gun")]
    public sealed class BattleMachineGunTableData : ScriptableTableData<string, BattleMachineGunTableData.Record> {
        /// <summary>
        /// 実弾の弾倉と連射設定
        /// </summary>
        [Serializable]
        public sealed class Record : BattleWeaponRecord, IBattleMachineGunMaster {
            /// <summary>装弾数</summary>
            public int magazine;
            /// <summary>一発の威力</summary>
            public int power;
            /// <summary>連射間隔（秒）</summary>
            public float interval;

            /// <inheritdoc/>
            public override bool IsLaser => false;
            /// <inheritdoc/>
            public int Magazine => magazine;
            /// <inheritdoc/>
            public int Power => power;
            /// <inheritdoc/>
            public float Interval => interval;
        }
    }
}
