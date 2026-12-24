using GameFramework;
using SampleGame.Core;

namespace SampleGame.OutGame.Domain {
    /// <summary>
    /// 出撃準備で参照するミッションのモデル
    /// </summary>
    public sealed class MissionModel : IIdModel<string> {
        /// <inheritdoc/>
        public string Id { get; private set; }
        /// <summary>ミッションのマスター</summary>
        public IBattleMissionMaster Master { get; private set; }

        /// <summary>
        /// ミッションモデルに参照するマスターを設定する
        /// </summary>
        /// <param name="master">ミッションのマスター</param>
        public void Setup(IBattleMissionMaster master) {
            Master = master;
        }

        /// <inheritdoc/>
        void IIdModel<string>.SetId(string id) => Id = id;
    }
}
