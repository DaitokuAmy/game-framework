using GameFramework;
using GameFramework.UISystem;
using TMPro;
using UnityEngine;
using static SampleGame.Battle.View.HudStyle;

namespace SampleGame.Battle.View {
    /// <summary>
    /// 任務と増援の予告、撃破スコアを表示する
    /// </summary>
    public sealed class MissionUIView : UIView {
        [SerializeField]
        private TMP_Text _rank;
        [SerializeField]
        private TMP_Text _wave;
        [SerializeField]
        private TMP_Text _remaining;
        [SerializeField]
        private TMP_Text _score;
        [SerializeField]
        private TMP_Text _countdown;

        private int _previousScore;
        private float _scoreUntil;

        /// <summary>
        /// 計器を防衛戦の表示値に接続する
        /// </summary>
        /// <param name="viewModel">防衛戦の表示値</param>
        /// <param name="scope">画面の有効期間</param>
        public void Bind(IHudViewModel viewModel, IScope scope) {
            viewModel.Mission.Subscribe(value => ShowMission(value.Rank, value.Wave, value.Countdown, value.Remaining, value.Kills, value.Score)).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void UpdateInternal(float deltaTime) {
            base.UpdateInternal(deltaTime);
            var gain = Mathf.Clamp01((_scoreUntil - Time.time) * 4.0f);
            _score.rectTransform.localScale = Vector3.one * (1.0f + 0.13f * gain);
            _score.color = Color.Lerp(Color.white, Amber, gain);
        }

        /// <summary>
        /// 次の増援と現在の戦果を表示する
        /// </summary>
        /// <param name="rank">難易度</param>
        /// <param name="wave">開始済みの波数</param>
        /// <param name="countdown">増援までの秒数</param>
        /// <param name="remaining">残り機数</param>
        /// <param name="kills">撃破数</param>
        /// <param name="score">戦果</param>
        private void ShowMission(string rank, int wave, float countdown, int remaining, int kills, int score) {
            _rank.text = rank;
            _wave.SetText("WAVE   {0:00} / 03", countdown > 0.0f ? wave + 1 : wave);
            _remaining.SetText("残敵   {0:00}    撃破   {1:00}", (float)remaining, kills);
            if (score > _previousScore) {
                _scoreUntil = Time.time + 0.25f;
            }

            _previousScore = score;
            _score.SetText("{0:000000}  PT", score);
            _countdown.transform.parent.gameObject.SetActive(countdown > 0.0f);
            if (countdown > 0.0f) {
                _countdown.SetText("第 {0} 波 接近中     {1:1} s", wave + 1, countdown);
            }
        }
    }
}
