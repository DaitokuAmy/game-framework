using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 主武器のマスターテーブル
    /// </summary>
    [CreateAssetMenu(fileName = "dat_gameplay_battle_weapon_table", menuName = "SampleGame/Table/Battle Weapon")]
    public sealed class BattleWeaponTableData : ScriptableTableData<string, BattleWeaponTableData.Record> {
        /// <summary>
        /// 主武器の定義
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string>, IBattleWeaponMaster {
            [SerializeField, Tooltip("主武器マスターの ID")]
            private string _id;
            [SerializeField, Tooltip("武器の表示名")]
            private string _name;
            [SerializeField, Tooltip("武器 Prefab のアセットキー")]
            private string _assetKey;
            [SerializeField, Tooltip("武器 ActorData のデータキー")]
            private string _dataKey;
            [SerializeField, Tooltip("一弾倉の装弾数")]
            private int _magazine;
            [SerializeField, Tooltip("一発の威力")]
            private int _power;
            [SerializeField, Tooltip("連射間隔（秒）")]
            private float _interval;
            [SerializeField, Tooltip("装填に必要な秒数")]
            private float _reloadDuration;
            [SerializeField, Tooltip("爆風の半径。直接攻撃では 0")]
            private float _blastRadius;

            /// <inheritdoc/>
            public string Id => _id;
            /// <inheritdoc/>
            public string Name => _name;
            /// <inheritdoc/>
            public string AssetKey => _assetKey;
            /// <inheritdoc/>
            public string DataKey => _dataKey;
            /// <inheritdoc/>
            public int Magazine => _magazine;
            /// <inheritdoc/>
            public int Power => _power;
            /// <inheritdoc/>
            public float Interval => _interval;
            /// <inheritdoc/>
            public float ReloadDuration => _reloadDuration;
            /// <inheritdoc/>
            public float BlastRadius => _blastRadius;
        }
    }
}
