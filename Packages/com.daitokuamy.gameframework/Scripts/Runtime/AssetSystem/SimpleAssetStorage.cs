namespace GameFramework.AssetSystem {
    /// <summary>
    /// 明示的に解放するまでアセットを保持するストレージ
    /// </summary>
    public sealed class SimpleAssetStorage : AssetStorage {
        /// <summary>コンストラクタ</summary>
        public SimpleAssetStorage(params IAssetLoader[] loaders) : base(loaders) {
        }
    }
}
