using GameFramework.AssetSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// キャラクター Prefab の読み込み要求
    /// </summary>
    public readonly struct CharacterPrefabAssetRequest : IAssetRequest<GameObject> {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// キャラクターのアセットキーから Prefab のアドレスを組み立てる
        /// </summary>
        /// <param name="assetKey">キャラクター ID とバリエーションを含むキー（例: chr_0001_00）</param>
        public CharacterPrefabAssetRequest(string assetKey) {
            var parts = assetKey?.Split('_');
            Address = parts != null && parts.Length == 3 && parts[0] == "chr" &&
                      !string.IsNullOrEmpty(parts[1]) && !string.IsNullOrEmpty(parts[2])
                ? $"Assets/SampleGameAssets/Actor/Character/{parts[1]}/Prefabs/pfb_act_{assetKey}.prefab"
                : string.Empty;
        }
    }

    /// <summary>
    /// フィールドシーンの読み込み要求
    /// </summary>
    public readonly struct FieldSceneRequest : ISceneRequest {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool ActivateOnLoad { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// フィールドのアセットキーからシーンのアドレスを組み立てる
        /// </summary>
        /// <param name="assetKey">フィールドを識別するキー（例: fld001）</param>
        /// <param name="activateOnLoad">ロード完了時にシーンをアクティブ化するか</param>
        public FieldSceneRequest(string assetKey, bool activateOnLoad = true) {
            Address = string.IsNullOrEmpty(assetKey)
                ? string.Empty
                : $"Assets/SampleGameAssets/Environment/Field/{assetKey}/scn_env_{assetKey}.unity";
            ActivateOnLoad = activateOnLoad;
        }
    }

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

        /// <summary>
        /// アセット ID が ASCII 数字四桁であるかを判定する
        /// </summary>
        /// <param name="assetId">検証するアセット ID</param>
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
