using GameFramework.AssetSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// ミッションサムネイルの読み込み要求
    /// </summary>
    public readonly struct MissionThumbnailAssetRequest : IAssetRequest<Texture2D> {
        /// <inheritdoc/>
        public string Address { get; }

        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// ミッションのアセットIDから読み込み要求を作成する
        /// </summary>
        /// <param name="assetId">ASCII 数字4桁のアセットID</param>
        public MissionThumbnailAssetRequest(string assetId) {
            Address = IsValidAssetId(assetId)
                ? $"Assets/SampleGameAssets/UI/Mission/{assetId}/Textures/tex_ui_mis_{assetId}_thumb.png"
                : string.Empty;
        }

        private static bool IsValidAssetId(string assetId) {
            if (assetId == null || assetId.Length != 4) {
                return false;
            }

            foreach (var digit in assetId) {
                if (digit < '0' || digit > '9') {
                    return false;
                }
            }

            return true;
        }
    }
}
