namespace SampleGame.Core {
    /// <summary>
    /// 出撃準備で参照するミッションの定義
    /// </summary>
    public interface IBattleMissionMaster {
        /// <summary>ミッションの固定 ID</summary>
        string Id { get; }
        /// <summary>ミッションの表示名</summary>
        string Name { get; }
        /// <summary>作戦の説明</summary>
        string Description { get; }
        /// <summary>サムネイルのアセットキー</summary>
        string ThumbnailAssetKey { get; }
        /// <summary>出撃先の BattleStage マスター ID</summary>
        string BattleStageId { get; }
        /// <summary>突撃機の BattleEnemy ID</summary>
        string StrikerBattleEnemyId { get; }
        /// <summary>狙撃機の BattleEnemy ID</summary>
        string SniperBattleEnemyId { get; }
        /// <summary>指揮機の BattleEnemy ID</summary>
        string CommanderBattleEnemyId { get; }
        /// <summary>第一波の機数</summary>
        int InitialCount { get; }
        /// <summary>狙撃機を投入する間隔（機数）</summary>
        int SniperInterval { get; }
        /// <summary>接近時に上乗せする飛行高度</summary>
        float ApproachHeight { get; }
    }
}
