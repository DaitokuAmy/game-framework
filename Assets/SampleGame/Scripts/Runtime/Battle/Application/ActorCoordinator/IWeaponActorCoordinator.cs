using System.Threading;
using Cysharp.Threading.Tasks;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトルで使用する武器 Actor の生存期間を管理する
    /// </summary>
    public interface IWeaponActorCoordinator {
        /// <summary>
        /// 指定した武器の ViewPort を取得する
        /// </summary>
        /// <param name="ownerId">装備者の ID</param>
        /// <param name="viewPort">取得した Weapon Actor の ViewPort</param>
        /// <returns>ViewPort を取得できた場合は true</returns>
        bool TryGetWeaponViewPort(string ownerId, out IWeaponActorViewPort viewPort);

        /// <summary>
        /// 武器のアセットを読み込み、装備者ごとに主武器 Actor を生成する
        /// </summary>
        /// <param name="ownerId">装備者の ID</param>
        /// <param name="assetKey">武器 Prefab のアセットキー</param>
        /// <param name="dataKey">武器 ActorData のデータキー</param>
        /// <param name="cancellationToken">生成を中止するトークン</param>
        UniTask CreateAsync(string ownerId, string assetKey, string dataKey, CancellationToken cancellationToken);

        /// <summary>
        /// 指定した武器の ViewModelPort を取得する
        /// </summary>
        /// <param name="ownerId">装備者の ID</param>
        /// <param name="viewModelPort">取得した Weapon Actor の ViewModelPort</param>
        /// <returns>ViewModelPort を取得できた場合は true</returns>
        bool TryGetWeaponViewModelPort(string ownerId, out IWeaponActorViewModelPort viewModelPort);

        /// <summary>
        /// 武器 Actor とその Body を解放する
        /// </summary>
        /// <param name="ownerId">解放する装備者の ID</param>
        void Delete(string ownerId);
    }
}
