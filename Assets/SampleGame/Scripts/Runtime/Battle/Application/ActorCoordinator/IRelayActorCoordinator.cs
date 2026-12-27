using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 中継機 Actor の生存期間を管理する
    /// </summary>
    public interface IRelayActorCoordinator {
        /// <summary>
        /// 指定位置に中継機 Actor を生成する
        /// </summary>
        /// <param name="relayId">中継機 Actor の ID</param>
        /// <param name="position">中継機の位置</param>
        void Create(string relayId, Vector3 position);

        /// <summary>
        /// 中継機 Actor の有効状態を切り替える
        /// </summary>
        /// <param name="relayId">中継機 Actor の ID</param>
        /// <param name="active">有効にするか</param>
        void SetActive(string relayId, bool active);

        /// <summary>
        /// 指定された中継機 Actor の ViewPort を取得する
        /// </summary>
        /// <param name="relayId">中継機 Actor の ID</param>
        /// <param name="viewPort">取得した中継機 Actor の ViewPort</param>
        /// <returns>ViewPort を取得できた場合はtrue</returns>
        bool TryGetRelayViewPort(string relayId, out IRelayActorViewPort viewPort);

        /// <summary>
        /// 指定された中継機 Actor とその Body を解放する
        /// </summary>
        /// <param name="relayId">中継機 Actor の ID</param>
        void Delete(string relayId);
    }
}
