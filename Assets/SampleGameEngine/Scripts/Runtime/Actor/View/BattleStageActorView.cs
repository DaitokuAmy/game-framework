using System;
using GameFramework;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// バトルステージのActorBodyを受け取るビュー
    /// </summary>
    public sealed class BattleStageActorView : GameFramework.ActorSystem.ActorView {
        /// <summary>
        /// ステージの表示状態をバインドする
        /// </summary>
        /// <param name="viewModel">ステージの表示状態</param>
        /// <param name="scope">表示状態の購読を管理するスコープ</param>
        public void Bind(BattleStageActorViewModel viewModel, IScope scope) {
            // ViewModel に表示状態を追加するときに購読を登録する
        }

        /// <summary>
        /// 指定された Locator のワールド座標と向きを取得する
        /// </summary>
        /// <param name="key">ステージに設定した Locator キー</param>
        /// <param name="pose">取得したワールド座標と向き</param>
        /// <returns>Locator が存在する場合は true</returns>
        public bool TryGetLocatorPose(string key, out Pose pose) {
            var locators = Body?.Locators;
            if (locators == null || Array.IndexOf(locators.GetKeys(), key) < 0) {
                pose = default;
                return false;
            }

            var locator = locators[key];
            pose = new Pose(locator.position, locator.rotation);
            return true;
        }
    }
}
