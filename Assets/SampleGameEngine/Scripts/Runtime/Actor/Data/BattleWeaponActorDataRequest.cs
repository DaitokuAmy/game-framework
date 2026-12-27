using GameFramework.AssetSystem;

namespace SampleGameEngine {
    /// <summary>
    /// バトル武器のActorデータの読み込み要求
    /// </summary>
    public readonly struct BattleWeaponActorDataRequest : IAssetRequest<BattleWeaponActorData> {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// 武器のデータキーからデータのアドレスを組み立てる
        /// </summary>
        /// <param name="dataKey">武器のデータキー（例: 0001）</param>
        public BattleWeaponActorDataRequest(string dataKey) {
            Address = string.IsNullOrEmpty(dataKey)
                ? string.Empty
                : $"Assets/SampleGameAssets/Actor/Weapon/{dataKey}/Data/dat_act_wpn_{dataKey}_battle.asset";
        }
    }
}
