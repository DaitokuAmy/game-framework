namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトルシーンの直接再生に使う出撃条件
    /// </summary>
    public readonly struct BattleDirectPlayDto {
        /// <summary>ミッション ID</summary>
        public string MissionId { get; }
        /// <summary>兵科 ID</summary>
        public string BattleLoadoutId { get; }
        /// <summary>武器 ID</summary>
        public string WeaponId { get; }
        /// <summary>難易度インデックス</summary>
        public int Difficulty { get; }

        /// <summary>
        /// シーンに設定された出撃条件を保持する
        /// </summary>
        /// <param name="missionId">ミッション ID</param>
        /// <param name="battleLoadoutId">兵科 ID</param>
        /// <param name="weaponId">武器 ID</param>
        /// <param name="difficulty">難易度インデックス</param>
        public BattleDirectPlayDto(string missionId, string battleLoadoutId, string weaponId, int difficulty) {
            MissionId = missionId;
            BattleLoadoutId = battleLoadoutId;
            WeaponId = weaponId;
            Difficulty = difficulty;
        }
    }
}
