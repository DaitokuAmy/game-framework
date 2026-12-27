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

        /// <summary>
        /// プレイヤーの移動入力を設定する
        /// </summary>
        /// <param name="input">ワールド座標での水平入力。ゼロで減速して停止する</param>
        void SetMoveInput(Vector3 input);
    }
}
