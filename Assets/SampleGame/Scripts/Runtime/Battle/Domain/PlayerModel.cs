using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// バトルに参加するプレイヤーのモデル
    /// </summary>
    public sealed class PlayerModel {
        /// <summary>プレイヤーのマスター</summary>
        public IBattlePlayerMaster Master { get; }

        /// <summary>
        /// 確定したプレイヤーのマスターを保持する
        /// </summary>
        /// <param name="master">プレイヤーのマスター</param>
        public PlayerModel(IBattlePlayerMaster master) {
            Master = master;
        }
    }
}
