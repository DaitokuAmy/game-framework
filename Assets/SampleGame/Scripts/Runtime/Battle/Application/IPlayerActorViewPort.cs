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
        /// 接地の観測に使うプレイヤー Body の Transform を取得する
        /// </summary>
        Transform GetBodyTransform();

        /// <summary>
        /// プレイヤーの現在の鉛直速度を取得する
        /// </summary>
        float GetVerticalVelocity();

        /// <summary>
        /// ジャンプ初速を適用し、ジャンプ Action を再生する
        /// </summary>
        /// <param name="speed">上向きの初速</param>
        void Jump(float speed);

        /// <summary>
        /// 射撃のモーションを再生する
        /// </summary>
        void Shoot();

        /// <summary>
        /// プレイヤーの移動入力を設定する
        /// </summary>
        /// <param name="input">ワールド座標での水平入力。ゼロで減速して停止する</param>
        void SetMoveInput(Vector3 input);

        /// <summary>
        /// 移動と独立した照準方向を設定する
        /// </summary>
        /// <param name="direction">ワールド方向</param>
        void SetAimDirection(Vector3 direction);
    }
}
