namespace SampleGame.Core {
    /// <summary>
    /// 敵機のマスター
    /// </summary>
    public interface IBattleEnemyMaster {
        /// <summary>敵機マスターの ID</summary>
        string Id { get; }
        /// <summary>敵機 Prefab のアセットキー</summary>
        string AssetKey { get; }
        /// <summary>補正前の耐久値</summary>
        int Health { get; }
        /// <summary>補正前の撃破点</summary>
        int Score { get; }
    }
}
