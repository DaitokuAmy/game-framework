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
        /// 装備者の照射表示を開始または更新する
        /// </summary>
        /// <param name="ownerId">装備者 ID</param>
        /// <param name="prefab">ビームの生成元</param>
        /// <param name="path">銃口からの射線</param>
        /// <param name="distance">終点までの距離</param>
        /// <param name="targetId">接触中の敵の個体 ID</param>
        void ShowBeam(string ownerId, GameObject prefab, Ray path, float distance, int? targetId);

        /// <summary>
        /// 装備者の照射表示を停止する
        /// </summary>
        /// <param name="ownerId">装備者 ID</param>
        void HideBeam(string ownerId);

        /// <summary>
        /// 飛行中の弾をすべて停止する
        /// </summary>
        void StopAll();
    }
}
