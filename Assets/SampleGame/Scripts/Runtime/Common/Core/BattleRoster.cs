using System;

namespace SampleGame.Core {
    /// <summary>
    /// 出撃時に解決した標準装備と任務別の敵編成
    /// </summary>
    public sealed class BattleRoster {
        /// <summary>選択した兵科の標準装備</summary>
        public IBattleLoadoutMaster Loadout { get; }
        /// <summary>装備する主武器</summary>
        public EquipmentSnapshot Weapon { get; }
        /// <summary>照射型の武器を装備した場合の性能</summary>
        public LaserSpec? Laser { get; }
        /// <summary>突撃機の定義</summary>
        public IBattleEnemyMaster Striker { get; }
        /// <summary>狙撃機の定義</summary>
        public IBattleEnemyMaster Sniper { get; }
        /// <summary>指揮機の定義</summary>
        public IBattleEnemyMaster Commander { get; }

        /// <summary>
        /// 防衛戦の編成を確定する
        /// </summary>
        /// <param name="loadout">標準装備</param>
        /// <param name="weapon">主武器</param>
        /// <param name="striker">突撃機</param>
        /// <param name="sniper">狙撃機</param>
        /// <param name="commander">指揮機</param>
        /// <param name="laser">照射型の武器を装備した場合の性能</param>
        public BattleRoster(IBattleLoadoutMaster loadout, EquipmentSnapshot weapon, IBattleEnemyMaster striker, IBattleEnemyMaster sniper, IBattleEnemyMaster commander, LaserSpec? laser = null) {
            Laser = laser;
            Loadout = loadout;
            Weapon = weapon;
            Striker = striker;
            Sniper = sniper;
            Commander = commander;
        }

        /// <summary>
        /// 機種に対応する敵機の定義を取得する
        /// </summary>
        /// <param name="type">機種</param>
        public IBattleEnemyMaster GetEnemy(DroneType type) => type switch {
            DroneType.Striker => Striker,
            DroneType.Sniper => Sniper,
            DroneType.Commander => Commander,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }
}
