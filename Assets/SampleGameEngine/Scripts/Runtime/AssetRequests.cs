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
    /// 敵機 Prefab の読み込み要求
    /// </summary>
    public readonly struct EnemyPrefabAssetRequest : IAssetRequest<GameObject> {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// 敵機のアセットキーから Prefab のアドレスを組み立てる
        /// </summary>
        /// <param name="assetKey">敵機 ID とバリエーションを含むキー（例: enm_0001_00）</param>
        public EnemyPrefabAssetRequest(string assetKey) {
            var parts = assetKey?.Split('_');
            Address = parts != null && parts.Length == 3 && parts[0] == "enm" &&
                      !string.IsNullOrEmpty(parts[1]) && !string.IsNullOrEmpty(parts[2])
                ? $"Assets/SampleGameAssets/Actor/Enemy/{parts[1]}/Prefabs/pfb_act_{assetKey}.prefab"
                : string.Empty;
        }
    }

    /// <summary>
    /// 武器 Prefab の読み込み要求
    /// </summary>
    public readonly struct WeaponPrefabAssetRequest : IAssetRequest<GameObject> {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// 武器のアセットキーから Prefab のアドレスを組み立てる
        /// </summary>
        /// <param name="assetKey">武器 ID とバリエーションを含むキー（例: wpn_0001_00）</param>
        public WeaponPrefabAssetRequest(string assetKey) {
            var parts = assetKey?.Split('_');
            Address = parts != null && parts.Length == 3 && parts[0] == "wpn" &&
                      !string.IsNullOrEmpty(parts[1]) && !string.IsNullOrEmpty(parts[2])
                ? $"Assets/SampleGameAssets/Actor/Weapon/{parts[1]}/Prefabs/pfb_act_{assetKey}.prefab"
                : string.Empty;
        }
    }

    /// <summary>
    /// カメラ Prefab の読み込み要求
    /// </summary>
    public readonly struct CameraPrefabAssetRequest : IAssetRequest<GameObject> {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// カメラのアセットキーから Prefab のアドレスを組み立てる
        /// </summary>
        /// <param name="assetKey">カメラのアセットキー</param>
        public CameraPrefabAssetRequest(string assetKey) {
            Address = string.IsNullOrWhiteSpace(assetKey)
                ? string.Empty
                : $"Assets/SampleGameAssets/Actor/Camera/{assetKey}/Prefabs/pfb_act_cam_{assetKey}.prefab";
        }
    }

    /// <summary>
    /// バトルステージシーンの読み込み要求
    /// </summary>
    public readonly struct BattleStageSceneRequest : ISceneRequest {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool ActivateOnLoad { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// ステージのアセットキーからシーンのアドレスを組み立てる
        /// </summary>
        /// <param name="assetKey">ステージを識別するキー（例: 0001）</param>
        /// <param name="activateOnLoad">ロード完了時にシーンをアクティブ化するか</param>
        public BattleStageSceneRequest(string assetKey, bool activateOnLoad = true) {
            Address = string.IsNullOrEmpty(assetKey)
                ? string.Empty
                : $"Assets/SampleGameAssets/Actor/Stage/{assetKey}/Scenes/scn_act_stg_{assetKey}_battle.unity";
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
