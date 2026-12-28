namespace SampleGame.Core {
    /// <summary>
    /// 主武器のマスター
    /// </summary>
    public interface IBattleWeaponMaster {
        /// <summary>主武器マスターの ID</summary>
        string Id { get; }
        /// <summary>武器の表示名</summary>
        string Name { get; }
        /// <summary>武器 Prefab のアセットキー</summary>
        string AssetKey { get; }
        /// <summary>武器 ActorData のデータキー</summary>
        string DataKey { get; }
        /// <summary>対象兵科 ID</summary>
        string RoleId { get; }
        /// <summary>新規開始時に所持するか</summary>
        bool InitiallyOwned { get; }
        /// <summary>照射型か</summary>
        bool IsLaser { get; }
        /// <summary>最大射程（m）</summary>
        float Range { get; }
        /// <summary>装填に必要な秒数</summary>
        float ReloadDuration { get; }
        /// <summary>爆風の半径。直接攻撃では 0</summary>
        float BlastRadius { get; }
        /// <summary>段階別の威力加算値</summary>
        int[] PowerBonuses { get; }
        /// <summary>段階別の容量加算値</summary>
        int[] CapacityBonuses { get; }
        /// <summary>段階別の装填短縮秒数</summary>
        float[] ReloadBonuses { get; }
        /// <summary>段階別の射程加算値</summary>
        float[] RangeBonuses { get; }
    }

    /// <summary>
    /// レーザーの照射性能
    /// </summary>
    public interface IBattleLaserMaster : IBattleWeaponMaster {
        /// <summary>エネルギー容量</summary>
        float Capacity { get; }
        /// <summary>毎秒消費量</summary>
        float Consumption { get; }
        /// <summary>秒間ダメージ</summary>
        float DamagePerSecond { get; }
        /// <summary>命中間隔（秒）</summary>
        float Interval { get; }
    }

    /// <summary>
    /// マシンガンの実弾性能
    /// </summary>
    public interface IBattleMachineGunMaster : IBattleWeaponMaster {
        /// <summary>一弾倉の装弾数</summary>
        int Magazine { get; }
        /// <summary>一発の威力</summary>
        int Power { get; }
        /// <summary>連射間隔（秒）</summary>
        float Interval { get; }
    }
}
