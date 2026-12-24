using System;
using System.Collections.Generic;

namespace GameFramework.Pooling {

    /// <summary>
    /// Key管理機能付きObjectPool
    /// </summary>
    public sealed class KeyedObjectPool<TKey, T> : IDisposable
        where TKey : notnull
        where T : class {

        private readonly Dictionary<TKey, ObjectPool<T, TKey>> _pools;
        private readonly PoolFactory _factory;

        private bool _disposed;

        /// <summary>ObjectPool返却用の関数定義</summary>
        public delegate ObjectPool<T, TKey> PoolFactory(TKey key);

        /// <summary>内部で保持されているPoolの数</summary>
        public int PoolCount => _pools.Count;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="factory">Pool生成用関数</param>
        /// <param name="initialKeyCapacity">内部確保するDictionaryの初期キャパシティ</param>
        /// <param name="comparer">内部確保するDictionaryのKey比較する処理</param>
        public KeyedObjectPool(
            PoolFactory factory,
            int initialKeyCapacity = 0,
            IEqualityComparer<TKey> comparer = null
        ) {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));

            _pools = initialKeyCapacity == 0
                ? new Dictionary<TKey, ObjectPool<T, TKey>>(comparer)
                : new Dictionary<TKey, ObjectPool<T, TKey>>(initialKeyCapacity, comparer);
        }

        /// <summary>
        /// ObjectPoolの取得
        /// </summary>
        public ObjectPool<T, TKey> GetPool(TKey key) {
            ThrowIfDisposed();
            if (_pools.TryGetValue(key, out var pool)) {
                return pool;
            }

            var created = _factory(key);
            _pools.Add(key, created);
            return created;
        }

        /// <summary>
        /// 要素を管理しているプールを取得する
        /// </summary>
        /// <param name="element">所属先を調べる要素</param>
        /// <returns>所属するプール。管理対象外の場合は null</returns>
        public ObjectPool<T, TKey> FindPool(T element) {
            ThrowIfDisposed();
            foreach (var pool in _pools.Values) {
                if (pool.Contains(element)) {
                    return pool;
                }
            }

            return null;
        }

        /// <summary>
        /// ObjectPoolから要素を取得
        /// </summary>
        public T Get(TKey key) {
            return GetPool(key).Get();
        }

        /// <summary>
        /// ObjectPoolに要素を返却
        /// </summary>
        public void Release(TKey key, T element) {
            ThrowIfDisposed();
            if (_pools.TryGetValue(key, out var pool)) {
                pool.Release(element);
            }
        }

        /// <summary>
        /// 要素を所属するプールに返却する
        /// </summary>
        /// <param name="element">返却する要素</param>
        public void Release(T element) {
            var pool = FindPool(element);
            if (pool == null) {
                throw new InvalidOperationException("Element is not tracked by any pool.");
            }

            pool.Release(element);
        }

        /// <summary>
        /// ObjectPoolの要素確保数を設定
        /// </summary>
        public void Prewarm(TKey key, int count) {
            GetPool(key).Prewarm(count);
        }

        /// <summary>
        /// ObjectPoolの中身をクリア
        /// </summary>
        public void Clear(TKey key) => Clear(key, clearActive: false);

        /// <summary>
        /// 指定したプールの要素を破棄する
        /// </summary>
        /// <param name="key">対象のプールのキー</param>
        /// <param name="clearActive">貸し出し中の要素も破棄するか</param>
        public void Clear(TKey key, bool clearActive) {
            ThrowIfDisposed();
            if (_pools.TryGetValue(key, out var pool)) {
                pool.Clear(clearActive);
            }
        }

        /// <summary>
        /// 全ObjectPoolの中身をクリア
        /// </summary>
        public void ClearAll() => ClearAll(clearActive: false);

        /// <summary>
        /// すべてのプールの要素を破棄する
        /// </summary>
        /// <param name="clearActive">貸し出し中の要素も破棄するか</param>
        public void ClearAll(bool clearActive) {
            ThrowIfDisposed();
            foreach (var pool in _pools.Values) {
                pool.Clear(clearActive);
            }
        }

        /// <summary>
        /// 全ObjectPoolのPoolingの有効無効切り替え
        /// </summary>
        public void SetPoolingEnabled(bool enabled, bool clearInactive = false) {
            ThrowIfDisposed();
            foreach (var pool in _pools.Values) {
                pool.SetPoolingEnabled(enabled, clearInactive);
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            foreach (var pool in _pools.Values) {
                pool.Dispose();
            }

            _pools.Clear();
        }

        /// <summary>
        /// 破棄済みのプールへの操作を拒否する
        /// </summary>
        private void ThrowIfDisposed() {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(KeyedObjectPool<TKey, T>));
            }
        }
    }
}
