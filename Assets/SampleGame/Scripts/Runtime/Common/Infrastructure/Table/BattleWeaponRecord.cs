using System;
using GameFramework;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 武器種別テーブルに共通するシリアライズ項目
    /// </summary>
    [Serializable]
    public abstract class BattleWeaponRecord : ITableRecord<string>, IBattleWeaponMaster {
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
        /// <summary>対象兵科 ID</summary>
        public string roleId;
        /// <summary>初期所持対象か</summary>
        public bool initiallyOwned;
        /// <summary>最大射程（m）</summary>
        public float range;
        /// <summary>段階別の威力加算値</summary>
        public int[] powerBonuses;
        /// <summary>段階別の容量加算値</summary>
        public int[] capacityBonuses;
        /// <summary>段階別の装填短縮秒数</summary>
        public float[] reloadBonuses;
        /// <summary>段階別の射程加算値</summary>
        public float[] rangeBonuses;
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
        public string RoleId => roleId;
        /// <inheritdoc/>
        public bool InitiallyOwned => initiallyOwned;
        /// <inheritdoc/>
        public abstract bool IsLaser { get; }
        /// <inheritdoc/>
        public float Range => range;
        /// <inheritdoc/>
        public float ReloadDuration => reloadDuration;
        /// <inheritdoc/>
        public float BlastRadius => blastRadius;
        /// <inheritdoc/>
        public int[] PowerBonuses => powerBonuses;
        /// <inheritdoc/>
        public int[] CapacityBonuses => capacityBonuses;
        /// <inheritdoc/>
        public float[] ReloadBonuses => reloadBonuses;
        /// <inheritdoc/>
        public float[] RangeBonuses => rangeBonuses;
    }
}
