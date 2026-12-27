using GameFramework.AssetSystem;

namespace SampleGameEngine {
    /// <summary>
    /// バトルステージのActorデータの読み込み要求
    /// </summary>
    public readonly struct BattleStageActorDataRequest : IAssetRequest<BattleStageActorData> {
        /// <inheritdoc/>
        public string Address { get; }
        /// <inheritdoc/>
        public bool IsValid => !string.IsNullOrEmpty(Address);

        /// <summary>
        /// ステージIDからデータのアドレスを組み立てる
        /// </summary>
        /// <param name="stageId">ステージID（例: 0001）</param>
        public BattleStageActorDataRequest(string stageId) {
            Address = string.IsNullOrEmpty(stageId)
                ? string.Empty
                : $"Assets/SampleGameAssets/Actor/Stage/{stageId}/Data/dat_act_stg_{stageId}_battle.asset";
        }
    }
}
