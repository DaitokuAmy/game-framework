namespace SampleGame.Core {
    /// <summary>
    /// バトルで使用するプレイヤーキャラクターの定義
    /// </summary>
    public interface IBattlePlayerMaster {
        /// <summary>プレイヤーマスターの ID</summary>
        string Id { get; }
        /// <summary>キャラクター Prefab のアセットキー</summary>
        string AssetKey { get; }
        /// <summary>キャラクター ActorData のデータキー</summary>
        string DataKey { get; }
    }
}
