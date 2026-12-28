using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 主武器のマスターテーブル
    /// </summary>
    [TableSchema("battle-weapon")]
    public sealed class BattleWeaponTableData : ScriptableTableData<string, BattleWeaponTableData.Record> {
        /// <summary>
        /// 主武器の定義
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattleWeaponMaster {
            /// <summary>主武器マスターの ID</summary>
            [Tooltip("主武器マスターの ID")]
            public string id;
            /// <summary>武器の表示名</summary>
            [Tooltip("武器の表示名")]
            public string name;
            /// <summary>武器 Prefab のアセットキー</summary>
            [Tooltip("武器 Prefab のアセットキー")]
            public string assetKey;
            /// <summary>武器 ActorData のデータキー</summary>
            [Tooltip("武器 ActorData のデータキー")]
            public string dataKey;
            /// <summary>一弾倉の装弾数</summary>
            [Tooltip("一弾倉の装弾数")]
            public int magazine;
            /// <summary>一発の威力</summary>
            [Tooltip("一発の威力")]
            public int power;
            /// <summary>連射間隔（秒）</summary>
            [Tooltip("連射間隔（秒）")]
            public float interval;
            /// <summary>装填に必要な秒数</summary>
            [Tooltip("装填に必要な秒数")]
            public float reloadDuration;
            /// <summary>爆風の半径。直接攻撃では 0</summary>
            [Tooltip("爆風の半径。直接攻撃では 0")]
            public float blastRadius;

            /// <inheritdoc/>
            public string Id => id;
            /// <inheritdoc/>
            public string Name => name;
            /// <inheritdoc/>
            public string AssetKey => assetKey;
            /// <inheritdoc/>
            public string DataKey => dataKey;
            /// <inheritdoc/>
            public int Magazine => magazine;
            /// <inheritdoc/>
            public int Power => power;
            /// <inheritdoc/>
            public float Interval => interval;
            /// <inheritdoc/>
            public float ReloadDuration => reloadDuration;
            /// <inheritdoc/>
            public float BlastRadius => blastRadius;
        }
    }
}
