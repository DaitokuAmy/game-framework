using System.Threading;
using Cysharp.Threading.Tasks;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトルカメラ Actor の生存期間を管理する
    /// </summary>
    public interface ICameraActorCoordinator {
        /// <summary>
        /// カメラ Prefab を読み込み Actor を生成する
        /// </summary>
        /// <param name="cameraId">カメラ Actor の ID</param>
        /// <param name="assetKey">カメラ Prefab のアセットキー</param>
        /// <param name="cancellationToken">生成を中止するトークン</param>
        UniTask CreateAsync(string cameraId, string assetKey, CancellationToken cancellationToken);

        /// <summary>
        /// 指定されたカメラ Actor の ViewPort を取得する
        /// </summary>
        /// <param name="cameraId">カメラ Actor の ID</param>
        /// <param name="viewPort">取得したカメラ Actor の ViewPort</param>
        /// <returns>ViewPort を取得できた場合はtrue</returns>
        bool TryGetCameraViewPort(string cameraId, out ICameraActorViewPort viewPort);

        /// <summary>
        /// 指定されたカメラ Actor とその Body を解放する
        /// </summary>
        /// <param name="cameraId">カメラ Actor の ID</param>
        void Delete(string cameraId);
    }
}
