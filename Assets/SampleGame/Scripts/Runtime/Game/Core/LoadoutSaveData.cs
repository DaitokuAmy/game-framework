using System;

namespace SampleGame.Game.Core {
    /// <summary>
    /// セーブデータに含まれる所持武器と兵科ごとの装備
    /// </summary>
    [Serializable]
    public sealed class LoadoutSaveData {
        /// <summary>
        /// 兵科ごとに保持する装備
        /// </summary>
        [Serializable]
        public struct Equipment {
            public string roleId;
            public string weaponId;
        }

        /// <summary>
        /// 武器ごとに保持する強化段階
        /// </summary>
        [Serializable]
        public struct WeaponProgress {
            public string weaponId;
            public int level;
            public int powerLevel;
            public int capacityLevel;
            public int reloadLevel;
            public int rangeLevel;
        }

        public int version;
        public string confirmedRoleId;
        public string[] ownedWeaponIds;
        public Equipment[] equipment;
        public WeaponProgress[] progress;

        /// <summary>
        /// 所持品と強化段階を維持したまま確定候補を作る
        /// </summary>
        /// <param name="roleId">新しい確定候補</param>
        public LoadoutSaveData WithRole(string roleId) => new() {
            version = version,
            confirmedRoleId = roleId,
            ownedWeaponIds = (string[])ownedWeaponIds.Clone(),
            equipment = (Equipment[])equipment.Clone(),
            progress = (WeaponProgress[])progress.Clone()
        };
    }
}
