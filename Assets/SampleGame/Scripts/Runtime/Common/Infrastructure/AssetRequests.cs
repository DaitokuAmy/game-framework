using GameFramework.AssetSystem;
using Object = UnityEngine.Object;

namespace SampleGame.Infrastructure {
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
            Address = $"Assets/SampleGame/Gameplay/Table/dat_gameplay_{assetKey}_table.gftable";
        }
    }
}
