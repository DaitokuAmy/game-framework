using GameFramework.AssetSystem;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// UIプレファブの読み込み要求
    /// </summary>
    public readonly struct UIPrefabAssetRequest : IAssetRequest<GameObject> {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public UIPrefabAssetRequest(string address) {
            Address = address;
        }
    }

    /// <summary>
    /// テーブルデータの読み込み要求
    /// </summary>
    public readonly struct TableDataRequest<TAsset> : IAssetRequest<TAsset>
        where TAsset : Object {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public TableDataRequest(string assetKey) {
            Address = $"Assets/SampleGame/System/Table/dat_{assetKey}_table.asset";
        }
    }
}