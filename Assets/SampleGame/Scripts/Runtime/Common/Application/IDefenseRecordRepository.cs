using SampleGame.Core;

namespace SampleGame.Application {
    /// <summary>
    /// 出撃準備と戦闘終了時に参照するローカル戦績
    /// </summary>
    public interface IDefenseRecordRepository {
        /// <summary>選択中の兵科</summary>
        SortieRole Role { get; set; }
        /// <summary>防衛成功回数</summary>
        int Wins { get; }
        /// <summary>撃破数の合計</summary>
        int Kills { get; }
        /// <summary>最高得点</summary>
        int BestScore { get; }

        /// <summary>
        /// 決着した一戦を記録する
        /// </summary>
        /// <param name="won">防衛成功か</param>
        /// <param name="kills">撃破数</param>
        /// <param name="score">獲得した得点</param>
        void Record(bool won, int kills, int score);
    }
}
