using System;
using System.Collections.Generic;
using System.Linq;
using SampleGame.Core;
using SampleGame.Game.Core;

namespace SampleGame.Game.Infrastructure {
    /// <summary>
    /// 武器マスターから性能と装備カタログを生成する
    /// </summary>
    public static class BattleWeaponMasterExtensions {
        /// <summary>
        /// 照射時間内に整数の命中威力を適用できるか調べる
        /// </summary>
        /// <param name="master">照射性能</param>
        /// <param name="range">武器共通の最大射程（m）</param>
        public static bool IsValid(this IBattleLaserMaster master, float range) {
            var duration = (double)master.Capacity / master.Consumption;
            var damage = (double)master.DamagePerSecond * master.Interval;
            return range > 0 && !float.IsInfinity(range) && master.Capacity > 0 && master.Consumption > 0 &&
                   duration < (double)long.MaxValue / TimeSpan.TicksPerSecond &&
                   master.Interval >= 1.0 / TimeSpan.TicksPerSecond && master.Interval <= duration &&
                   damage >= 1 && damage <= int.MaxValue;
        }

        /// <summary>
        /// 武器共通の射程と照射性能を結合する
        /// </summary>
        /// <param name="master">照射性能</param>
        /// <param name="range">射程（m）</param>
        public static LaserSpec CreateSpec(this IBattleLaserMaster master, float range) =>
            new((decimal)master.Capacity, (decimal)master.Consumption, (decimal)master.DamagePerSecond, (decimal)master.Interval, range);

        /// <summary>
        /// 武器種別テーブルの定義から装備カタログを作る
        /// </summary>
        /// <param name="weapons">すべての武器種別の定義</param>
        public static EquipmentCatalog CreateCatalog(this IEnumerable<IBattleWeaponMaster> weapons) {
            var catalog = new EquipmentCatalog();
            foreach (var group in weapons.GroupBy(weapon => weapon.Id)) {
                if (string.IsNullOrEmpty(group.Key) || group.Count() != 1) {
                    continue;
                }

                var weapon = group.First();
                if (weapon is IBattleLaserMaster laser && !laser.IsValid(weapon.Range)) {
                    continue;
                }
                var spec = (weapon as IBattleLaserMaster)?.CreateSpec(weapon.Range);
                var gun = weapon as IBattleMachineGunMaster;
                var snapshot = EquipmentSnapshot.Create(weapon, gun?.Magazine ?? 0, gun?.Power ?? 0, gun?.Interval ?? 0,
                    spec, weapon.ReloadDuration, weapon.Range);
                catalog.Add(snapshot, weapon.PowerBonuses ?? new[] { 0 }, weapon.CapacityBonuses ?? new[] { 0 },
                    weapon.ReloadBonuses ?? new[] { 0f }, weapon.RangeBonuses ?? new[] { 0f });
            }
            return catalog;
        }
    }
}
