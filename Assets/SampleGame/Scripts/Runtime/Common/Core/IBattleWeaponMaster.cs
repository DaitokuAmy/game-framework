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
        /// <summary>一弾倉の装弾数</summary>
        int Magazine { get; }
        /// <summary>一発の威力</summary>
        int Power { get; }
        /// <summary>連射間隔（秒）</summary>
        float Interval { get; }
        /// <summary>装填に必要な秒数</summary>
        float ReloadDuration { get; }
        /// <summary>爆風の半径。直接攻撃では 0</summary>
        float BlastRadius { get; }
    }
}
