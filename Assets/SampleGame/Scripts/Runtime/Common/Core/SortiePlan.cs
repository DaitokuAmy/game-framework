using System;

namespace SampleGame.Core {
    /// <summary>
    /// 出撃確認時に確定する任務、装備、難易度
    /// </summary>
    public readonly struct SortiePlan {
        /// <summary>任務の固定 ID</summary>
        public string MissionId { get; }
        /// <summary>選択した標準装備の ID</summary>
        public string BattleLoadoutId { get; }
        /// <summary>出撃確定時の武器 ID</summary>
        public string WeaponId => Weapon?.Id;
        /// <summary>強化補正適用後の性能</summary>
        public EquipmentSnapshot Weapon { get; }
        /// <summary>難易度。EASY を 0 とする</summary>
        public int Difficulty { get; }
        /// <summary>難易度の表示名</summary>
        public string Rank => Difficulty switch { 0 => "EASY", 1 => "NORMAL", 2 => "HARD", 3 => "HARDEST", _ => "INFERNO" };

        /// <summary>
        /// 出撃時の選択を固定する
        /// </summary>
        /// <param name="missionId">ミッション ID</param>
        /// <param name="battleLoadoutId">選択した標準装備の ID</param>
        /// <param name="difficulty">難易度のインデックス</param>
        /// <param name="weapon">確定済みの武器性能</param>
        public SortiePlan(string missionId, string battleLoadoutId, int difficulty, EquipmentSnapshot weapon = null) {
            if (difficulty < 0 || difficulty > 4) {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }

            MissionId = missionId;
            BattleLoadoutId = battleLoadoutId;
            Weapon = weapon;
            Difficulty = difficulty;
        }
    }
}
