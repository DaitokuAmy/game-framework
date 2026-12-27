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
    }
}
