using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 中継機、飛行機械、戦闘情報の表示を操作する
    /// </summary>
    public interface IDefenseViewPort {
        /// <summary>
        /// 一回分の戦闘結果を表示する
        /// </summary>
        /// <param name="state">防衛状況</param>
        /// <param name="player">プレイヤーのルート</param>
        /// <param name="aim">画面中央の照準</param>
        void Present(IDefenseState state, Transform player, Ray aim);

        /// <summary>
        /// 決着後の戦場と戦果表示を進める
        /// </summary>
        /// <param name="state">確定した防衛結果</param>
        /// <param name="progress">演出の進行率</param>
        void PresentResult(IDefenseState state, float progress);

        /// <summary>
        /// 戦闘表示を終了する
        /// </summary>
        void Hide();
    }
}
