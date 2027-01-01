using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// バトルで使用するミッションのモデル
    /// </summary>
    public sealed class MissionModel {
        /// <summary>ミッションのマスター</summary>
        public IBattleMissionMaster Master { get; }

        /// <summary>
        /// 確定したミッションのマスターを保持する
        /// </summary>
        /// <param name="master">ミッションのマスター</param>
        public MissionModel(IBattleMissionMaster master) {
            Master = master;
        }
    }
}
