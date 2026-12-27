using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 敵機の生成と解放、表示操作の取得
    /// </summary>
    public interface IEnemyActorCoordinator {
        /// <summary>
        /// 出現前に機種の Prefab を用意する
        /// </summary>
        /// <param name="assetKey">機種別の Prefab キー</param>
        /// <param name="prefab">敵機の生成元</param>
        void RegisterPrefab(string assetKey, GameObject prefab);

        /// <summary>
        /// 個体に機種別の Body を割り当てる
        /// </summary>
        /// <param name="enemyId">出現時の個体 ID</param>
        /// <param name="assetKey">準備済みの Prefab キー</param>
        IEnemyActorViewPort Create(int enemyId, string assetKey);

        /// <summary>
        /// 個体に対応する表示操作を取得する
        /// </summary>
        /// <param name="enemyId">出現時の個体 ID</param>
        /// <param name="viewPort">取得した表示操作</param>
        bool TryGetEnemyViewPort(int enemyId, out IEnemyActorViewPort viewPort);

        /// <summary>
        /// 退場した個体を削除する
        /// </summary>
        /// <param name="enemyId">出現時の個体 ID</param>
        void Delete(int enemyId);

        /// <summary>
        /// 表示中の全個体を削除する
        /// </summary>
        void DeleteAll();
    }
}
