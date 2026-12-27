using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトルで使用するキャラクター Actor の生存期間を管理する
    /// </summary>
    public interface IPlayerActorCoordinator {
        /// <summary>
        /// 指定したプレイヤーの ViewPort を取得する
        /// </summary>
        /// <param name="playerId">プレイヤー Actor の ID</param>
        /// <param name="viewPort">取得した Player Actor の ViewPort</param>
        /// <returns>ViewPort を取得できた場合は true</returns>
        bool TryGetPlayerViewPort(string playerId, out IPlayerActorViewPort viewPort);

        /// <summary>
        /// プレイヤーのアセットを読み込み、スポーン地点に Actor を生成する
        /// </summary>
        /// <param name="playerId">プレイヤーの ID</param>
        /// <param name="assetKey">キャラクター Prefab のアセットキー</param>
        /// <param name="dataKey">キャラクター ActorData のデータキー</param>
        /// <param name="spawn">スポーン地点のワールド座標と向き</param>
        /// <param name="cancellationToken">生成を中止するトークン</param>
        UniTask CreateAsync(string playerId, string assetKey, string dataKey, Pose spawn, CancellationToken cancellationToken);

        /// <summary>
        /// 指定したプレイヤーの ViewModelPort を取得する
        /// </summary>
        /// <param name="playerId">プレイヤー Actor の ID</param>
        /// <param name="viewModelPort">取得した Player Actor の ViewModelPort</param>
        /// <returns>ViewModelPort を取得できた場合は true</returns>
        bool TryGetPlayerViewModelPort(string playerId, out IPlayerActorViewModelPort viewModelPort);

        /// <summary>
        /// プレイヤー Actor とその Body を解放する
        /// </summary>
        /// <param name="playerId">解放するプレイヤー Actor の ID</param>
        void Delete(string playerId);
    }
}
