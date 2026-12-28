namespace SampleGame.Core {
    /// <summary>
    /// 出撃準備と戦闘で共有する解決済みの主武器
    /// </summary>
    public class EquipmentSnapshot : IBattleWeaponMaster {
        /// <inheritdoc/>
        public string Id { get; }
        /// <inheritdoc/>
        public string RoleId { get; }
        /// <inheritdoc/>
        public string Name { get; }
        /// <inheritdoc/>
        public string AssetKey { get; }
        /// <inheritdoc/>
        public string DataKey { get; }
        /// <inheritdoc/>
        public bool InitiallyOwned { get; }
        /// <inheritdoc/>
        public bool IsLaser => Laser.HasValue;
        /// <inheritdoc/>
        public float Range { get; }
        /// <summary>装弾数</summary>
        public int Magazine { get; }
        /// <summary>一発の威力</summary>
        public int Power { get; }
        /// <summary>連射間隔</summary>
        public float Interval { get; }
        /// <inheritdoc/>
        public float ReloadDuration { get; }
        /// <inheritdoc/>
        public float BlastRadius { get; }
        /// <inheritdoc/>
        public int[] PowerBonuses { get; }
        /// <inheritdoc/>
        public int[] CapacityBonuses { get; }
        /// <inheritdoc/>
        public float[] ReloadBonuses { get; }
        /// <inheritdoc/>
        public float[] RangeBonuses { get; }
        /// <summary>照射性能</summary>
        public LaserSpec? Laser { get; }

        /// <summary>
        /// マスターの寿命に依存しない性能を固定する
        /// </summary>
        /// <param name="weapon">武器の基本定義</param>
        /// <param name="magazine">装弾数</param>
        /// <param name="power">一発の威力</param>
        /// <param name="interval">連射間隔（秒）</param>
        /// <param name="laser">レーザーの照射性能</param>
        /// <param name="reloadDuration">装填時間（秒）</param>
        /// <param name="range">射程（m）</param>
        private EquipmentSnapshot(IBattleWeaponMaster weapon, int magazine, int power, float interval, LaserSpec? laser,
            float reloadDuration, float range) {
            Id = weapon.Id;
            RoleId = weapon.RoleId;
            Name = weapon.Name;
            AssetKey = weapon.AssetKey;
            DataKey = weapon.DataKey;
            InitiallyOwned = weapon.InitiallyOwned;
            BlastRadius = weapon.BlastRadius;
            PowerBonuses = weapon.PowerBonuses;
            CapacityBonuses = weapon.CapacityBonuses;
            ReloadBonuses = weapon.ReloadBonuses;
            RangeBonuses = weapon.RangeBonuses;
            Magazine = magazine;
            Power = power;
            Interval = interval;
            Laser = laser;
            ReloadDuration = reloadDuration;
            Range = range;
        }

        /// <summary>
        /// 武器種別に対応する解決済み性能を生成する
        /// </summary>
        /// <param name="weapon">武器の基礎定義</param>
        /// <param name="magazine">装弾数</param>
        /// <param name="power">威力</param>
        /// <param name="interval">連射間隔</param>
        /// <param name="laser">照射性能</param>
        /// <param name="reloadDuration">装填時間</param>
        /// <param name="range">射程</param>
        public static EquipmentSnapshot Create(IBattleWeaponMaster weapon, int magazine, int power, float interval,
            LaserSpec? laser, float reloadDuration, float range) =>
            laser is { } spec
                ? new ResolvedLaser(weapon, spec, reloadDuration, range)
                : new ResolvedMachineGun(weapon, magazine, power, interval, reloadDuration, range);

        /// <summary>
        /// 強化後の実弾性能を公開する
        /// </summary>
        private sealed class ResolvedMachineGun : EquipmentSnapshot, IBattleMachineGunMaster {
            public ResolvedMachineGun(IBattleWeaponMaster weapon, int magazine, int power, float interval, float reloadDuration, float range)
                : base(weapon, magazine, power, interval, null, reloadDuration, range) { }
        }

        /// <summary>
        /// 強化後の照射性能を公開する
        /// </summary>
        private sealed class ResolvedLaser : EquipmentSnapshot, IBattleLaserMaster {
            public float Capacity => (float)Laser.Value.Capacity;
            public float Consumption => (float)Laser.Value.Consumption;
            public float DamagePerSecond => (float)Laser.Value.DamagePerSecond;
            float IBattleLaserMaster.Interval => (float)((double)Laser.Value.IntervalTicks / System.TimeSpan.TicksPerSecond);

            public ResolvedLaser(IBattleWeaponMaster weapon, LaserSpec laser, float reloadDuration, float range)
                : base(weapon, 0, 0, 0, laser, reloadDuration, range) { }
        }
    }
}
