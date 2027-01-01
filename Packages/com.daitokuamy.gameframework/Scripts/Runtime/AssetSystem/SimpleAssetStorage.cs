namespace GameFramework.AssetSystem {
    /// <summary>
    /// 明示的に解放するまでアセットを保持するストレージ
    /// </summary>
    public sealed class SimpleAssetStorage : AssetStorage {
        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="loaders">アセットの読み込みに使用するローダー</param>
        public SimpleAssetStorage(params IAssetLoader[] loaders) : base(loaders) {
        }
    }
}