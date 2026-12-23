using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.AssetSystem;
using SampleGame.Infrastructure;
using SampleGame.OutGame.Application;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.OutGame.Infrastructure {
    /// <summary>
    /// 出撃準備セッションで使う UI アセットを保持する
    /// </summary>
    public sealed class UIAssetRepository : IUIAssetRepository, IDisposable {
        private readonly SimpleAssetStorage _storage = new(AssetUtility.CreateAssetLoaders());

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            _storage.Dispose();
        }

        /// <inheritdoc/>
        UniTask<Texture2D> IUIAssetRepository.LoadThumbnailAsync(string assetKey, CancellationToken cancellationToken) {
            cancellationToken.ThrowIfCancellationRequested();
            var request = new MissionThumbnailAssetRequest(assetKey);
            return request.IsValid
                ? _storage.LoadAsync<Texture2D, MissionThumbnailAssetRequest>(request, cancellationToken)
                : UniTask.FromResult<Texture2D>(null);
        }
    }
}
