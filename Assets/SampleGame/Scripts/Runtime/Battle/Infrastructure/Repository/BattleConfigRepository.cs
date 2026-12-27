using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework.AssetSystem;
using SampleGame.Battle.Application;
using SampleGame.Infrastructure;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// セッション中に使用するバトル共通設定を管理
    /// </summary>
    public sealed class BattleConfigRepository : IBattleConfigRepository, IDisposable {
        private const string ConfigAddress = "Assets/SampleGame/Gameplay/Config/dat_gameplay_battle_config.asset";

        private readonly SimpleAssetStorage _assetStorage = new(AssetUtility.CreateAssetLoaders());

        private BattleConfigData _config;

        /// <inheritdoc/>
        IBattleConfig IBattleConfigRepository.Config => _config;

        /// <inheritdoc/>
        async UniTask IBattleConfigRepository.LoadAsync(CancellationToken cancellationToken) {
            var config = await _assetStorage.LoadAsync<BattleConfigData>(ConfigAddress, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (config == null) {
                throw new InvalidOperationException($"バトル設定を読み込めませんでした: {ConfigAddress}");
            }
            _config = config;
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            _config = null;
            _assetStorage.Dispose();
        }
    }
}
