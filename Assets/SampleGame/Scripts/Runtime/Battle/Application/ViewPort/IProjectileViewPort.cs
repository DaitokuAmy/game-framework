using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 発射する弾の再生と一括停止を操作する
    /// </summary>
    public interface IProjectileViewPort {
        /// <summary>
        /// 射線に沿って弾を再生する
        /// </summary>
        /// <param name="prefab">発射する弾の Prefab</param>
        /// <param name="ray">銃口からの射線</param>
        /// <param name="distance">最大移動距離</param>
        IProjectileHandle Play(GameObject prefab, Ray ray, float distance);

        /// <summary>
        /// 飛行中の弾をすべて停止する
        /// </summary>
        void StopAll();
    }
}
