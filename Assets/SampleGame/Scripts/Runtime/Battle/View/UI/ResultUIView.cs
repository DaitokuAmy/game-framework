using GameFramework;
using GameFramework.UISystem;
using TMPro;
using UnityEngine;
using static SampleGame.Battle.View.HudStyle;

namespace SampleGame.Battle.View {
    /// <summary>
    /// 戦果とスコアのカウントアップ演出を表示する
    /// </summary>
    public sealed class ResultUIView : UIView {
        [SerializeField]
        private TMP_Text _resultHeader;
        [SerializeField]
        private TMP_Text _outcome;
        [SerializeField]
        private TMP_Text _resultStatus;
        [SerializeField]
        private TMP_Text _resultWave;
        [SerializeField]
        private TMP_Text _resultKills;
        [SerializeField]
        private TMP_Text _resultIntegrity;
        [SerializeField]
        private TMP_Text _finalScore;
        [SerializeField]
        private CanvasGroup _resultShade;
        [SerializeField]
        private CanvasGroup _titleGroup;
        [SerializeField]
        private CanvasGroup _scoreGroup;
        [SerializeField]
        private CanvasGroup _statsGroup;
        [SerializeField]
        private CanvasGroup _returnGroup;
        [SerializeField]
        private RectTransform _letterboxTop;
        [SerializeField]
        private RectTransform _letterboxBottom;
        [SerializeField]
        private RectTransform _scoreLine;

        /// <summary>
        /// 計器を防衛戦の表示値に接続する
        /// </summary>
        /// <param name="viewModel">防衛戦の表示値</param>
        /// <param name="scope">画面の有効期間</param>
        public void Bind(IHudViewModel viewModel, IScope scope) {
            viewModel.Result.Subscribe(value => {
                if (value is { } result) {
                    ShowResult(result.Won, result.ArmorLost, result.Rank, result.Weapon, result.Wave, result.Kills, result.Integrity);
                    SetResultProgress(viewModel.ResultProgress.Value, result.Score);
                }
            }).RegisterTo(scope);
            viewModel.ResultProgress.Subscribe(progress => {
                if (viewModel.Result.Value is { } result) {
                    SetResultProgress(progress, result.Score);
                }
            }).RegisterTo(scope);
        }

        /// <summary>
        /// 確定した戦闘結果を表示する
        /// </summary>
        /// <param name="won">防衛に成功したか</param>
        /// <param name="destroyed">プレイヤーの装甲が尽きたか</param>
        /// <param name="rank">難易度</param>
        /// <param name="weapon">使用武器</param>
        /// <param name="wave">到達した波数</param>
        /// <param name="kills">撃破数</param>
        /// <param name="integrity">中継機の耐久率</param>
        private void ShowResult(bool won, bool destroyed, string rank, string weapon, int wave, int kills, int integrity) {
            _resultHeader.text = $"SIGNAL BREAK     /     {rank}     /     {weapon}";
            _outcome.text = won ? "防衛成功" : "作戦失敗";
            _outcome.color = won ? Color.white : Red;
            _resultStatus.text = won ? "通信回線の復旧を確認" : destroyed ? "装甲損壊により作戦を中断" : "中継機の信号が消失";
            _resultWave.SetText("{0:00} / 03", wave);
            _resultKills.SetText("{0:00}", kills);
            _resultIntegrity.SetText("{0} %", integrity);
        }

        /// <summary>
        /// カメラが被写体を捉えてから戦果を順に表示する
        /// </summary>
        /// <param name="progress">決着演出の進行率</param>
        /// <param name="score">最終得点</param>
        private void SetResultProgress(float progress, int score) {
            var bars = Mathf.SmoothStep(0.0f, 1.0f, progress / 0.09f);
            _letterboxTop.localScale = _letterboxBottom.localScale = new Vector3(1.0f, bars, 1.0f);
            _resultShade.alpha = Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(0.26f, 0.56f, progress));
            Reveal(_titleGroup, progress, 0.34f);
            Reveal(_scoreGroup, progress, 0.47f);
            Reveal(_statsGroup, progress, 0.64f);
            Reveal(_returnGroup, progress, 0.86f);
            var count = Mathf.InverseLerp(0.5f, 0.89f, progress);
            var amount = 1.0f - (1.0f - count) * (1.0f - count);
            _finalScore.SetText("{0:000000}", Mathf.RoundToInt(score * amount));
            _scoreLine.localScale = new Vector3(amount, 1.0f, 1.0f);
            var pop = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.89f, 0.98f, progress));
            _finalScore.rectTransform.localScale = Vector3.one * (1.0f + pop * 0.055f);
        }

        /// <summary>
        /// 戦果の各段を左からフェードインする
        /// </summary>
        /// <param name="group">表示する段</param>
        /// <param name="progress">演出の進行率</param>
        /// <param name="start">表示を開始する進行率</param>
        private static void Reveal(CanvasGroup group, float progress, float start) {
            var t = Mathf.SmoothStep(0.0f, 1.0f, (progress - start) / 0.13f);
            group.alpha = t;
            ((RectTransform)group.transform).anchoredPosition = Vector2.left * (48.0f * (1.0f - t));
        }
    }
}
