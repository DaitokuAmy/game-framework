using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework.AssetSystem;
using GameFramework.UISystem;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// SampleGame の Screen Prefab をロードし、解放する
    /// </summary>
    public sealed class UIScreenPrefabLoader : IUIScreenPrefabLoader, IDisposable {
        private readonly SimpleAssetStorage _storage = new(AssetUtility.CreateAssetLoaders());
        private readonly Dictionary<string, int> _referenceCounts = new();

        /// <inheritdoc/>
        public async UniTask<GameObject> LoadAsync(string assetId, CancellationToken cancellationToken) {
            var prefab = await _storage.LoadAsync<GameObject, UIPrefabAssetRequest>(new UIPrefabAssetRequest(assetId), cancellationToken);
            if (prefab != null) {
                _referenceCounts.TryGetValue(assetId, out var count);
                _referenceCounts[assetId] = count + 1;
            }

            return prefab;
        }

        /// <inheritdoc/>
        public void Unload(string assetId) {
            if (!_referenceCounts.TryGetValue(assetId, out var count)) {
                return;
            }

            if (count > 1) {
                _referenceCounts[assetId] = count - 1;
                return;
            }

            _referenceCounts.Remove(assetId);
            _storage.Unload<GameObject, UIPrefabAssetRequest>(new UIPrefabAssetRequest(assetId));
        }

        /// <inheritdoc/>
        public void Dispose() {
            _referenceCounts.Clear();
            _storage.Dispose();
        }
    }
}
