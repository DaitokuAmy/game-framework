using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// バトルで使用するステージのモデル
    /// </summary>
    public sealed class StageModel {
        /// <summary>ステージのマスター</summary>
        public IBattleStageMaster Master { get; }

        /// <summary>
        /// 確定したステージのマスターを保持する
        /// </summary>
        /// <param name="master">ステージのマスター</param>
        public StageModel(IBattleStageMaster master) {
            Master = master;
        }
    }
}
