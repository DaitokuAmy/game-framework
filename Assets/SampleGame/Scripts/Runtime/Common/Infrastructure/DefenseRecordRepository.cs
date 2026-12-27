using SampleGame.Application;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// 防衛戦の戦績と選択した装備を端末に保存する
    /// </summary>
    public sealed class DefenseRecordRepository : IDefenseRecordRepository {
        /// <summary>戦績保存キーの接頭辞</summary>
        private const string Prefix = "SignalBreak.";

        /// <inheritdoc/>
        public SortieRole Role {
            get => (SortieRole)PlayerPrefs.GetInt(Prefix + "Role");
            set {
                PlayerPrefs.SetInt(Prefix + "Role", (int)value);
                PlayerPrefs.Save();
            }
        }
        /// <inheritdoc/>
        public int Wins => PlayerPrefs.GetInt(Prefix + "Wins");
        /// <inheritdoc/>
        public int Kills => PlayerPrefs.GetInt(Prefix + "Kills");
        /// <inheritdoc/>
        public int BestScore => PlayerPrefs.GetInt(Prefix + "BestScore");

        /// <inheritdoc/>
        public void Record(bool won, int kills, int score) {
            PlayerPrefs.SetInt(Prefix + "Wins", Wins + (won ? 1 : 0));
            PlayerPrefs.SetInt(Prefix + "Kills", Kills + kills);
            PlayerPrefs.SetInt(Prefix + "BestScore", Mathf.Max(BestScore, score));
            PlayerPrefs.Save();
        }
    }
}
