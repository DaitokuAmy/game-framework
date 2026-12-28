using UnityEngine;
using Cysharp.Threading.Tasks;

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
        /// 指定方向に回避動作を開始する
        /// </summary>
        /// <param name="travel">ワールド座標での水平移動量</param>
        /// <param name="duration">回避動作の秒数</param>
        void DodgeRoll(Vector3 travel, float duration);

        /// <summary>
        /// 射撃のモーションを再生する
        /// </summary>
        void Shoot();

        /// <summary>
        /// 装填の所要時間に合わせて上半身の動きを切り替える
        /// </summary>
        /// <param name="duration">装填時間（秒）</param>
        void Reload(float duration);

        /// <summary>
        /// 装填の表示を終了する
        /// </summary>
        void EndReload();

        /// <summary>
        /// 戦果の表示中は決着時のポーズを維持する
        /// </summary>
        /// <param name="won">防衛に成功したか</param>
        void ShowResult(bool won);

        /// <summary>
        /// 武器操作を継続しながら被弾の反動を再生する
        /// </summary>
        void ReactToHit();

        /// <summary>
        /// 倒れ込みから拘束ループを再生する
        /// </summary>
        void PlayRestraint();

        /// <summary>
        /// 起き上がりの再生が終了するまで待つ
        /// </summary>
        UniTask PlayRestraintReleaseAsync();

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
