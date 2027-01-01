using System;
using System.Collections.Generic;
using System.Linq;
using SampleGame.Core;

namespace SampleGame.Game.Core {
    /// <summary>
    /// 武器の基礎性能と性能項目別のレベル補正を照合する
    /// </summary>
    public sealed class EquipmentCatalog {
        private readonly Dictionary<string, (EquipmentSnapshot Weapon, int[] Power, int[] Capacity, float[] Reload, float[] Range)> _entries = new();

        /// <summary>初期所持と装備を検査する基礎性能一覧</summary>
        public IEnumerable<EquipmentSnapshot> Weapons => _entries.Values.Select(entry => entry.Weapon);

        /// <summary>
        /// 武器ごとにレベル順の補正値を登録する
        /// </summary>
        /// <param name="weapon">基礎性能</param>
        /// <param name="power">威力加算値</param>
        /// <param name="capacity">装弾数またはエネルギー加算値</param>
        /// <param name="reload">装填短縮秒数</param>
        /// <param name="range">射程加算値</param>
        public void Add(EquipmentSnapshot weapon, int[] power, int[] capacity, float[] reload, float[] range) {
            _entries.Add(weapon.Id, (weapon, power.ToArray(), capacity.ToArray(), reload.ToArray(), range.ToArray()));
        }

        /// <summary>
        /// 保存済みレベルに対応する補正を基礎性能に一度だけ反映する
        /// </summary>
        /// <param name="weaponId">所持武器 ID</param>
        /// <param name="progress">項目別の強化段階</param>
        /// <param name="equipment">出撃用の性能</param>
        public bool TryApplyProgress(string weaponId, LoadoutSaveData.WeaponProgress progress, out EquipmentSnapshot equipment) {
            equipment = null;
            if (string.IsNullOrEmpty(weaponId) || !_entries.TryGetValue(weaponId, out var entry) ||
                progress.level < 0 || (uint)progress.powerLevel >= entry.Power.Length ||
                (uint)progress.capacityLevel >= entry.Capacity.Length || (uint)progress.reloadLevel >= entry.Reload.Length ||
                (uint)progress.rangeLevel >= entry.Range.Length) {
                return false;
            }

            var weapon = entry.Weapon;
            var power = entry.Power[progress.powerLevel];
            var capacity = entry.Capacity[progress.capacityLevel];
            var reload = weapon.ReloadDuration - entry.Reload[progress.reloadLevel];
            var range = weapon.Range + entry.Range[progress.rangeLevel];
            if (!(reload > 0 && range > 0) || float.IsInfinity(reload) || float.IsInfinity(range) ||
                power < 0 || capacity < 0 || string.IsNullOrWhiteSpace(weapon.AssetKey) || string.IsNullOrWhiteSpace(weapon.DataKey)) {
                return false;
            }

            if (weapon.Laser is { } laser) {
                var damage = laser.DamagePerSecond + power;
                if (damage * laser.IntervalTicks / TimeSpan.TicksPerSecond > int.MaxValue) {
                    return false;
                }
                var spec = new LaserSpec(laser.Capacity + capacity, laser.Consumption, damage,
                    (decimal)laser.IntervalTicks / TimeSpan.TicksPerSecond, range);
                equipment = EquipmentSnapshot.Create(weapon, 0, 0, 0, spec, reload, range);
            }
            else {
                if (weapon.Magazine <= 0 || weapon.Power <= 0 || !(weapon.Interval > 0) || float.IsInfinity(weapon.Interval) ||
                    weapon.Magazine > int.MaxValue - capacity || weapon.Power > int.MaxValue - power) {
                    return false;
                }
                equipment = EquipmentSnapshot.Create(weapon, weapon.Magazine + capacity, weapon.Power + power,
                    weapon.Interval, null, reload, range);
            }
            return true;
        }
    }
}
