using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 生成済み Player Actor の View を操作するポート
    /// </summary>
    public interface IPlayerActorViewPort {
        /// <summary>
        /// カメラが追従するプレイヤーの Transform を取得する
        /// </summary>
        Transform GetCameraTarget();
    }
}
