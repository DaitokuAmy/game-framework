using System;

using SampleGame.Core;
using SampleGame.Game.Core;

namespace SampleGame.Game.Infrastructure {
    /// <summary>
    /// 1プレイ分の永続データをまとめるセーブファイルのルート
    /// </summary>
    [Serializable]
    internal sealed class SignalBreakSaveData {
        /// <summary>
        /// 通算の防衛戦績
        /// </summary>
        [Serializable]
        public sealed class BattleRecords {
            /// <summary>防衛成功数</summary>
            public int wins;
            /// <summary>撃破数</summary>
            public int kills;
            /// <summary>最高得点</summary>
            public int bestScore;
        }

        /// <summary>戦績。既存のセーブと互換性を保つため保存フィールド名を維持する</summary>
        public BattleRecords defenseRecords;
        /// <summary>セーブファイル全体の形式バージョン</summary>
        public int version;
        /// <summary>所持武器と兵科ごとの装備</summary>
        public LoadoutSaveData loadout;
    }
}
