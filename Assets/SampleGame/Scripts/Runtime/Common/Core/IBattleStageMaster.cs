namespace SampleGame.Core {
    /// <summary>
    /// バトルで使用するステージの定義
    /// </summary>
    public interface IBattleStageMaster {
        /// <summary>ミッションが参照するステージ ID</summary>
        string Id { get; }
        /// <summary>Stage Actor を解決するアセットキー</summary>
        string AssetKey { get; }
        /// <summary>将来使用するデータキー</summary>
        string DataKey { get; }
        /// <summary>基地の床を描画するか</summary>
        bool HasDeck { get; }
    }
}
