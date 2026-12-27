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
    }
}
