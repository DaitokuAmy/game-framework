using System.Threading;
using Cysharp.Threading.Tasks;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトルで使用する Stage Actor の生存期間を管理する
    /// </summary>
    public interface IStageActorCoordinator {
        /// <summary>
        /// 生成済み Stage Actor の ViewPort を取得する
        /// </summary>
        /// <param name="viewPort">取得した Stage Actor の ViewPort</param>
        /// <returns>ViewPort を取得できた場合は true</returns>
        bool TryGetStageViewPort(out IStageActorViewPort viewPort);

        /// <summary>
        /// ステージシーンを読み込み、Stage Actor を生成する
        /// </summary>
        /// <param name="stageAssetKey">Stage Actor のアセットキー</param>
        /// <param name="cancellationToken">生成を中止するトークン</param>
        UniTask CreateAsync(string stageAssetKey, CancellationToken cancellationToken);

        /// <summary>
        /// ステージシーンをアクティブにする
        /// </summary>
        void Activate();

        /// <summary>
        /// ステージをアクティブにする前のシーンを復元する
        /// </summary>
        void Deactivate();

        /// <summary>
        /// Stage Actor を削除し、ステージシーンを解放する
        /// </summary>
        void Delete();
    }
}
