using System;

namespace SampleGame.Core {
    /// <summary>
    /// 出撃確認時に確定する任務、装備、難易度
    /// </summary>
    public readonly struct SortiePlan {
        /// <summary>任務の固定 ID</summary>
        public string MissionId { get; }
        /// <summary>選択した兵科</summary>
        public SortieRole Role { get; }
        /// <summary>難易度。EASY を 0 とする</summary>
        public int Difficulty { get; }
        /// <summary>難易度の表示名</summary>
        public string Rank => Difficulty switch { 0 => "EASY", 1 => "NORMAL", 2 => "HARD", 3 => "HARDEST", _ => "INFERNO" };
        /// <summary>装備の呼称</summary>
        public string Weapon => Role switch { SortieRole.WingDiver => "ARC SMG", SortieRole.AirRaider => "NOVA GL", SortieRole.Fencer => "RAIL GUN", _ => "SABLE AR" };
        /// <summary>装甲の上限</summary>
        public int Armor => Role switch { SortieRole.WingDiver => 85, SortieRole.AirRaider => 110, SortieRole.Fencer => 180, _ => 130 };
        /// <summary>一弾倉の装弾数</summary>
        public int Magazine => Role switch { SortieRole.WingDiver => 60, SortieRole.AirRaider => 8, SortieRole.Fencer => 6, _ => 32 };
        /// <summary>装填に必要な秒数</summary>
        public float ReloadDuration => 1.7f;
        /// <summary>一発の威力</summary>
        public int Power => Role switch { SortieRole.WingDiver => 14, SortieRole.AirRaider => 74, SortieRole.Fencer => 175, _ => 29 };
        /// <summary>連射間隔（秒）</summary>
        public float Interval => Role switch { SortieRole.WingDiver => 0.065f, SortieRole.AirRaider => 0.48f, SortieRole.Fencer => 0.62f, _ => 0.13f };

        /// <summary>
        /// 出撃時の選択を固定する
        /// </summary>
        /// <param name="missionId">ミッション ID</param>
        /// <param name="role">選択した兵科</param>
        /// <param name="difficulty">難易度のインデックス</param>
        public SortiePlan(string missionId, SortieRole role, int difficulty) {
            if (difficulty < 0 || difficulty > 4) {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }

            MissionId = missionId;
            Role = role;
            Difficulty = difficulty;
        }
    }
}
