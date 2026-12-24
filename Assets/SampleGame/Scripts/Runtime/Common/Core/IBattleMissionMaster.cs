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
    }
}
