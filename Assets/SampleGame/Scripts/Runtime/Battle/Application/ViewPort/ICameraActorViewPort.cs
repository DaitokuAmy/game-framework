using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトルカメラの表示を操作するポート
    /// </summary>
    public interface ICameraActorViewPort {
        /// <summary>
        /// カメラが追従する Transform を設定する
        /// </summary>
        /// <param name="target">追従対象。解除する場合はnull</param>
        void SetFollowTarget(Transform target);

        /// <summary>
        /// カメラの前方を取得する
        /// </summary>
        Vector3 GetForward();

        /// <summary>
        /// 画面中央を通る照準のレイを取得する
        /// </summary>
        Ray GetAimRay();

        /// <summary>
        /// カメラのヨーとピッチを変更する
        /// </summary>
        /// <param name="rotation">水平と垂直の入力から求めた回転量（度）</param>
        void Rotate(Vector2 rotation);

        /// <summary>
        /// 回避中の低い姿勢に合わせて追従位置を下げて戻す
        /// </summary>
        /// <param name="duration">回避動作の秒数</param>
        void FollowDodgeRoll(float duration);

        /// <summary>
        /// 決着演出の進行に合わせてプレイヤーまたは失った中継機を映す
        /// </summary>
        /// <param name="won">防衛に成功したか</param>
        /// <param name="destroyedRelay">中継機を失った場合の破壊地点</param>
        /// <param name="progress">演出の進行率</param>
        void SetResultShot(bool won, Vector3? destroyedRelay, float progress);
    }
}
