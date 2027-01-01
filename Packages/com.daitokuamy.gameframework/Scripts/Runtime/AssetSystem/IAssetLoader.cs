using UnityEngine;

namespace GameFramework.AssetSystem {
    /// <summary>
    /// 単一バックエンドに対するアセットローダー
    /// </summary>
    public interface IAssetLoader {
        /// <summary>
        /// 読み込み可能か
        /// </summary>
        /// <typeparam name="TAsset">読み込むアセットの型</typeparam>
        /// <param name="address">読み込むアセットのアドレス</param>
        bool CanLoad<TAsset>(string address)
            where TAsset : Object;

        /// <summary>
        /// アセットの読み込み
        /// </summary>
        /// <typeparam name="TAsset">読み込むアセットの型</typeparam>
        /// <param name="address">読み込むアセットのアドレス</param>
        IAssetLoadHandle<TAsset> LoadAsync<TAsset>(string address)
            where TAsset : Object;
    }
}
