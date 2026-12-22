using System.Threading;
using System;
using Cysharp.Threading.Tasks;
using GameFramework.AssetSystem;
using GameFramework.UISystem;
using GameFramework;
using SampleGame.Infrastructure;
using UnityEngine;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// SampleGame の Screen と Dialog の Prefab をロードする
    /// </summary>
    internal sealed class UIPrefabLoader : IUIScreenPrefabLoader, IDisposable {
        private readonly SimpleAssetStorage _storage = new(AssetUtility.CreateAssetLoaders());

        /// <inheritdoc/>
        public UniTask<GameObject> LoadAsync(string assetId, CancellationToken cancellationToken) {
            cancellationToken.ThrowIfCancellationRequested();
            return _storage.LoadAsync<GameObject, UIPrefabAssetRequest>(new UIPrefabAssetRequest(assetId))
                .ToUniTask<GameObject>();
        }

        /// <inheritdoc/>
        public void Unload(string assetId) {
            _storage.Unload<GameObject, UIPrefabAssetRequest>(new UIPrefabAssetRequest(assetId));
        }

        /// <inheritdoc/>
        public void Dispose() => _storage.Dispose();
    }
}