using UnityEngine;

namespace GameFramework.ProjectileSystem {
    /// <summary>
    /// 飛翔体用制御用インターフェース
    /// </summary>
    public interface IProjectileController {
        /// <summary>
        /// 飛翔開始
        /// </summary>
        void Play();

        /// <summary>
        /// 更新処理
        /// </summary>
        /// <param name="deltaTime">変位時間</param>
        /// <returns>次の更新でも移動するなら true。false の更新で移動した区間も衝突判定の対象となる</returns>
        bool Tick(float deltaTime);

        /// <summary>
        /// 飛翔終了
        /// </summary>
        /// <param name="stopPosition">停止時に更新する座標(特に指定なければnull)</param>
        void Stop(Vector3? stopPosition);
    }
}
