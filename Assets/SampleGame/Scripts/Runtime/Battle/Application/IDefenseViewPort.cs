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
        /// <param name="hasDeck">基地の床を描画するか</param>
        void Present(IDefenseState state, Transform player, Ray aim, bool hasDeck);

        /// <summary>
        /// 戦闘表示を終了する
        /// </summary>
        void Hide();
    }
}
