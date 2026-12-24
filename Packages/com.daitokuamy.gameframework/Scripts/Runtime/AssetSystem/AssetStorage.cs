using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Object = UnityEngine.Object;

namespace GameFramework.AssetSystem {
    /// <summary>
    /// アセットの読み込みとキャッシュを管理する基底クラス
    /// </summary>
    public abstract class AssetStorage : IDisposable {
        /// <summary>アセット型とアドレスで識別するキャッシュキー</summary>
        private protected readonly struct CacheKey : IEquatable<CacheKey> {
            private readonly Type _assetType;
            private readonly string _address;

            /// <summary>コンストラクタ</summary>
            public CacheKey(Type assetType, string address) {
                _assetType = assetType;
                _address = address;
            }

            /// <inheritdoc/>
            public bool Equals(CacheKey other) {
                return _assetType == other._assetType && _address == other._address;
            }

            /// <inheritdoc/>
            public override bool Equals(object obj) {
                return obj is CacheKey other && Equals(other);
            }

            /// <inheritdoc/>
            public override int GetHashCode() {
                return HashCode.Combine(_assetType, _address);
            }
        }

        /// <summary>キャッシュが所有する読み込みハンドル</summary>
        private abstract class CacheEntry {
            /// <summary>ハンドルを解放する</summary>
            public abstract void Release(Exception failure = null);
        }

        /// <summary>複数の呼び出し元で読み込み結果を共有するキャッシュエントリ</summary>
        private sealed class CacheEntry<TAsset> : CacheEntry
            where TAsset : Object {
            private readonly IAssetLoadHandle<TAsset> _handle;
            private readonly UniTaskCompletionSource<TAsset> _completionSource = new();
            private bool _released;

            /// <summary>共有する読み込みタスク</summary>
            public UniTask<TAsset> Task => _completionSource.Task;
            /// <summary>読み込み済みのアセット</summary>
            public TAsset Asset => _handle.IsDone && _handle.Exception == null ? _handle.Asset : null;

            /// <summary>コンストラクタ</summary>
            public CacheEntry(IAssetLoadHandle<TAsset> handle) {
                _handle = handle;
            }

            /// <summary>ハンドルの完了を監視し、失敗時はキャッシュを取り除く</summary>
            public async UniTask MonitorAsync(AssetStorage owner, CacheKey key) {
                while (!_released && !_handle.IsDone) {
                    await UniTask.Yield();
                }

                if (_released) {
                    return;
                }

                var failure = _handle.Exception;
                if (failure != null) {
                    if (owner != null) {
                        owner.Release(key, failure);
                    }
                    else {
                        Release(failure);
                    }

                    return;
                }

                var asset = _handle.Asset;
                if (owner == null) {
                    _handle.Release();
                }

                _completionSource.TrySetResult(asset);
            }

            /// <inheritdoc/>
            public override void Release(Exception failure = null) {
                _released = true;
                _handle.Release();
                if (failure != null) {
                    _completionSource.TrySetException(failure);
                }
                else {
                    _completionSource.TrySetCanceled();
                }
            }
        }

        private readonly IAssetLoader[] _loaders;
        private readonly Dictionary<CacheKey, CacheEntry> _entries = new();
        private bool _disposed;

        /// <summary>コンストラクタ</summary>
        protected AssetStorage(params IAssetLoader[] loaders) {
            _loaders = loaders ?? Array.Empty<IAssetLoader>();
        }

        /// <inheritdoc/>
        public virtual void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            Clear();
        }

        /// <summary>アセットを読み込む。キャンセルは呼び出し元の待機にのみ適用する</summary>
        public virtual UniTask<TAsset> LoadAsync<TAsset>(string address, CancellationToken cancellationToken = default)
            where TAsset : Object {
            ThrowIfDisposed();
            if (cancellationToken.IsCancellationRequested) {
                return UniTask.FromCanceled<TAsset>(cancellationToken);
            }

            var key = new CacheKey(typeof(TAsset), address);
            if (_entries.TryGetValue(key, out var cachedEntry)) {
                OnAccess(key);
                return ((CacheEntry<TAsset>)cachedEntry).Task.AttachExternalCancellation(cancellationToken);
            }

            var handle = LoadAssetAsyncInternal<TAsset>(address);
            var entry = new CacheEntry<TAsset>(handle);
            var isCacheable = handle.IsValid;
            if (isCacheable) {
                _entries.Add(key, entry);
            }

            entry.MonitorAsync(isCacheable ? this : null, key).Forget();
            if (_entries.ContainsKey(key)) {
                OnAccess(key);
            }

            return entry.Task.AttachExternalCancellation(cancellationToken);
        }

        /// <summary>アセットをアンロードする</summary>
        public virtual void Unload<TAsset>(string address)
            where TAsset : Object {
            ThrowIfDisposed();
            Release(new CacheKey(typeof(TAsset), address));
        }

        /// <summary>すべてのアセットをアンロードする</summary>
        public virtual void Clear() {
            var entries = new List<CacheEntry>(_entries.Values);
            _entries.Clear();
            OnCleared();

            foreach (var entry in entries) {
                entry.Release();
            }
        }

        /// <summary>読み込み済みのアセット取得を試みる</summary>
        public bool TryGet<TAsset>(string address, out TAsset asset)
            where TAsset : Object {
            ThrowIfDisposed();
            var key = new CacheKey(typeof(TAsset), address);
            if (_entries.TryGetValue(key, out var entry)) {
                OnAccess(key);
                asset = ((CacheEntry<TAsset>)entry).Asset;
                return asset != null;
            }

            asset = null;
            return false;
        }

        /// <summary>読み込み済みのアセットを取得する</summary>
        public TAsset GetAsset<TAsset>(string address)
            where TAsset : Object {
            return TryGet<TAsset>(address, out var asset) ? asset : null;
        }

        /// <summary>解決したローダーで読み込みを開始する</summary>
        protected IAssetLoadHandle<TAsset> LoadAssetAsyncInternal<TAsset>(string address)
            where TAsset : Object {
            return ResolveLoader<TAsset>(address).LoadAsync<TAsset>(address);
        }

        /// <summary>エントリを追加または参照したときに呼ばれる</summary>
        private protected virtual void OnAccess(CacheKey key) {
        }

        /// <summary>エントリを削除したときに呼ばれる</summary>
        private protected virtual void OnRemoved(CacheKey key) {
        }

        /// <summary>全エントリを削除したときに呼ばれる</summary>
        private protected virtual void OnCleared() {
        }

        /// <summary>エントリを削除し、ハンドルを解放する</summary>
        private protected void Release(CacheKey key, Exception failure = null) {
            if (_entries.Remove(key, out var entry)) {
                OnRemoved(key);
                entry.Release(failure);
            }
        }

        /// <summary>破棄後の操作を拒否する</summary>
        private void ThrowIfDisposed() {
            if (_disposed) {
                throw new ObjectDisposedException(GetType().Name);
            }
        }

        /// <summary>読み込み可能なローダーを解決する</summary>
        private IAssetLoader ResolveLoader<TAsset>(string address)
            where TAsset : Object {
            if (string.IsNullOrEmpty(address)) {
                throw new ArgumentException("Asset address is empty.", nameof(address));
            }

            for (var i = 0; i < _loaders.Length; i++) {
                var loader = _loaders[i];
                if (loader != null && loader.CanLoad<TAsset>(address)) {
                    return loader;
                }
            }

            throw new InvalidOperationException($"No asset loader can load '{address}'.");
        }
    }
}
