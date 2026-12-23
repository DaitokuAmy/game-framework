using System;
using System.Collections.Generic;

namespace GameFramework.AssetSystem {
    /// <summary>
    /// 容量を超えると最も長く参照されていないアセットを解放するストレージ
    /// </summary>
    public sealed class LruAssetStorage : AssetStorage {
        private readonly int _capacity;
        private readonly Dictionary<CacheKey, LinkedListNode<CacheKey>> _nodes = new();
        private readonly LinkedList<CacheKey> _cacheOrder = new();

        /// <summary>コンストラクタ</summary>
        public LruAssetStorage(int capacity, params IAssetLoader[] loaders) : base(loaders) {
            if (capacity <= 0) {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be greater than zero.");
            }

            _capacity = capacity;
        }

        /// <inheritdoc/>
        private protected override void OnAccess(CacheKey key) {
            if (_nodes.TryGetValue(key, out var node)) {
                _cacheOrder.Remove(node);
                _cacheOrder.AddLast(node);
                return;
            }

            _nodes.Add(key, _cacheOrder.AddLast(key));
            if (_nodes.Count > _capacity) {
                Release(_cacheOrder.First.Value);
            }
        }

        /// <inheritdoc/>
        private protected override void OnRemoved(CacheKey key) {
            if (_nodes.Remove(key, out var node)) {
                _cacheOrder.Remove(node);
            }
        }

        /// <inheritdoc/>
        private protected override void OnCleared() {
            _nodes.Clear();
            _cacheOrder.Clear();
        }
    }
}
