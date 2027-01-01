using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 生成済み Stage Actor の View を操作するポート
    /// </summary>
    public interface IStageActorViewPort {
        /// <summary>
        /// 指定された Locator のワールド座標と向きを取得する
        /// </summary>
        /// <param name="key">ステージに設定した Locator キー</param>
        /// <param name="pose">取得したワールド座標と向き</param>
        /// <returns>Locator が存在する場合は true</returns>
        bool TryGetLocatorPose(string key, out Pose pose);
    }
}
