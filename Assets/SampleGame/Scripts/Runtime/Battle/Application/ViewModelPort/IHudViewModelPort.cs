using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 防衛戦の進行と決着を HUD に反映する
    /// </summary>
    public interface IHudViewModelPort {
        /// <summary>
        /// 戦況とレーダーの投影基準を設定する
        /// </summary>
        /// <param name="state">防衛状況</param>
        /// <param name="player">プレイヤーの位置</param>
        /// <param name="direction">照準方向</param>
        void SetBattle(IDefenseState state, Vector3 player, Vector3 direction);

        /// <summary>
        /// 確定済みの戦果と演出の進行率を設定する
        /// </summary>
        /// <param name="state">決着時の防衛状況</param>
        /// <param name="progress">演出の進行率</param>
        void SetResult(IDefenseState state, float progress);
    }
}
