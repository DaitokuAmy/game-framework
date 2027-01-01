using System;
using System.Threading;
using Cysharp.Threading.Tasks;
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
        /// <summary>保持するミッションサムネイルの最大数</summary>
        private const int ThumbnailCacheCapacity = 8;

        private readonly LruAssetStorage _storage = new(ThumbnailCacheCapacity, AssetUtility.CreateAssetLoaders());

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            _storage.Dispose();
        }

        /// <inheritdoc/>
        UniTask<Texture2D> IUIAssetRepository.LoadThumbnailAsync(MissionThumbnailAssetRequest request, CancellationToken cancellationToken) {
            if (cancellationToken.IsCancellationRequested) {
                return UniTask.FromCanceled<Texture2D>(cancellationToken);
            }

            if (!request.IsValid) {
                return UniTask.FromResult<Texture2D>(null);
            }

            return _storage.LoadAsync<Texture2D>(request.Address, cancellationToken);
        }
    }
}
