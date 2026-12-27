using GameFramework.AssetSystem;

namespace SampleGameEngine {
    /// <summary>
    /// バトルキャラクターのActorデータの読み込み要求
    /// </summary>
    public readonly struct BattleCharacterActorDataRequest : IAssetRequest<BattleCharacterActorData> {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// キャラクターIDからデータのアドレスを組み立てる
        /// </summary>
        /// <param name="characterId">キャラクターID（例: 0001）</param>
        public BattleCharacterActorDataRequest(string characterId) {
            Address = string.IsNullOrEmpty(characterId)
                ? string.Empty
                : $"Assets/SampleGameAssets/Actor/Character/{characterId}/Data/dat_act_chr_{characterId}_battle.asset";
        }
    }
}
