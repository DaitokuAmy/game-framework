using SampleGame.Core;
using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 個体 ID で取得する敵機の表示操作
    /// </summary>
    public interface IEnemyActorViewPort {
        /// <summary>
        /// 受け判定を登録するためのルートを取得する
        /// </summary>
        Transform GetBodyTransform();

        /// <summary>
        /// 飛行中の姿勢と被弾状態を反映する
        /// </summary>
        /// <param name="enemy">対象の機体の観測値</param>
        /// <param name="target">機首を向ける目標</param>
        void Present(IEnemyState enemy, Vector3 target);
    }
}
