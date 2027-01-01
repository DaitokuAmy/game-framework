using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace GameFramework.Pooling {
    /// <summary>
    /// Unity非依存のPoolクラス
    /// </summary>
    public sealed class ObjectPool<T> : ObjectPool<T, NoContext> 
        where T : class {
        /// <summary>
        /// Pool関数アダプター
        /// </summary>
        private static class PoolAdapters {
            public static Func<NoContext, T> Create(Func<T> f) => _ => f();
            public static Action<NoContext, T> Action(Action<T> a) => a is null ? null : (_, e) => a(e);
        }
        
        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="createFunc">要素生成処理</param>
        /// <param name="actionOnGet">要素取得時処理</param>
        /// <param name="actionOnRelease">要素返却時処理</param>
        /// <param name="actionOnDestroy">要素廃棄時処理</param>
        /// <param name="collectionCheck">不正な返却などがあった際に例外をスローするか</param>
        /// <param name="defaultCapacity">初期状態の要素確保数</param>
        /// <param name="maxSize">要素確保最大数</param>
        public ObjectPool(
            Func<T> createFunc,
            Action<T> actionOnGet = null,
            Action<T> actionOnRelease = null,
            Action<T> actionOnDestroy = null,
            bool collectionCheck = false,
            int defaultCapacity = 0,
            int maxSize = int.MaxValue
        )
            : base(
                context: default,
                createFunc: PoolAdapters.Create(createFunc),
                actionOnGet: PoolAdapters.Action(actionOnGet),
                actionOnRelease: PoolAdapters.Action(actionOnRelease),
                actionOnDestroy: PoolAdapters.Action(actionOnDestroy),
                collectionCheck: collectionCheck,
                defaultCapacity: defaultCapacity,
                maxSize: maxSize
            ) {
        }
    }

    /// <summary>
    /// Unity非依存のPoolクラス
    /// </summary>
    public class ObjectPool<T, TContext> : IDisposable
        where T : class {
        private sealed class InstanceComparer : IEqualityComparer<T> {
            /// <inheritdoc/>
            public bool Equals(T x, T y) => ReferenceEquals(x, y);

            /// <inheritdoc/>
            public int GetHashCode(T obj) => RuntimeHelpers.GetHashCode(obj);
        }

        private readonly TContext _context;
        private readonly Func<TContext, T> _createFunc;
        private readonly Action<TContext, T> _actionOnGet;
        private readonly Action<TContext, T> _actionOnRelease;
        private readonly Action<TContext, T> _actionOnDestroy;
        private readonly HashSet<T> _activeItems = new(new InstanceComparer());

        private readonly bool _collectionCheck;
        private readonly int _maxSize;

        private bool _disposed;
        private T[] _items;
        private int _inactiveCount;
        private bool _poolingEnabled = true;

        /// <summary>貸し出し中の要素数</summary>
        public int ActiveCount => _activeItems.Count;
        /// <summary>返却済みの要素数</summary>
        public int InactiveCount => _inactiveCount;
        /// <summary>プーリングが有効か</summary>
        public bool PoolingEnabled => _poolingEnabled;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="context">各種関数コール時渡すコンテキスト情報</param>
        /// <param name="createFunc">要素生成処理</param>
        /// <param name="actionOnGet">要素取得時処理</param>
        /// <param name="actionOnRelease">要素返却時処理</param>
        /// <param name="actionOnDestroy">要素廃棄時処理</param>
        /// <param name="collectionCheck">不正な返却などがあった際に例外をスローするか</param>
        /// <param name="defaultCapacity">初期状態の要素確保数</param>
        /// <param name="maxSize">要素確保最大数</param>
        public ObjectPool(
            TContext context,
            Func<TContext, T> createFunc,
            Action<TContext, T> actionOnGet = null,
            Action<TContext, T> actionOnRelease = null,
            Action<TContext, T> actionOnDestroy = null,
            bool collectionCheck = false,
            int defaultCapacity = 0,
            int maxSize = int.MaxValue
        ) {
            if (defaultCapacity < 0) {
                throw new ArgumentOutOfRangeException(nameof(defaultCapacity));
            }

            if (maxSize < 1) {
                throw new ArgumentOutOfRangeException(nameof(maxSize));
            }

            _context = context;
            _createFunc = createFunc ?? throw new ArgumentNullException(nameof(createFunc));
            _actionOnGet = actionOnGet;
            _actionOnRelease = actionOnRelease;
            _actionOnDestroy = actionOnDestroy;
            _collectionCheck = collectionCheck;
            _maxSize = maxSize;

            _items = defaultCapacity == 0 ? Array.Empty<T>() : new T[defaultCapacity];
            _inactiveCount = 0;
        }

        /// <summary>
        /// 廃棄処理
        /// </summary>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            Clear(clearActive: true);
        }

        /// <summary>
        /// プールから要素を取得する
        /// </summary>
        public T Get() {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(ObjectPool<T>));
            }
            
            T element;
            if (_poolingEnabled && _inactiveCount > 0) {
                _inactiveCount--;
                element = _items[_inactiveCount];
                _items[_inactiveCount] = null;
            }
            else {
                element = _createFunc(_context);
            }

            if (element == null || !_activeItems.Add(element)) {
                throw new InvalidOperationException("The pool factory must return an available element.");
            }

            _actionOnGet?.Invoke(_context, element);
            return element;
        }

        /// <summary>
        /// 要素をプールに返却
        /// </summary>
        /// <param name="element">返却する要素</param>
        public void Release(T element) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(ObjectPool<T>));
            }
            
            if (element == null) {
                throw new ArgumentNullException(nameof(element));
            }
            
            if (!_activeItems.Remove(element)) {
                if (_collectionCheck && ContainsInactive(element)) {
                    throw new InvalidOperationException("Trying to release an object that is already in the pool.");
                }

                return;
            }

            if (!_poolingEnabled) {
                _actionOnRelease?.Invoke(_context, element);
                _actionOnDestroy?.Invoke(_context, element);
                return;
            }

            if (element is IPoolable poolable) {
                poolable.ResetForPool();
            }

            _actionOnRelease?.Invoke(_context, element);

            if (_inactiveCount >= _maxSize) {
                _actionOnDestroy?.Invoke(_context, element);
                return;
            }

            EnsureCapacity(_inactiveCount + 1);
            _items[_inactiveCount++] = element;
        }

        /// <summary>
        /// 指定数だけ事前生成
        /// </summary>
        public void Prewarm(int count) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(ObjectPool<T>));
            }
            
            if (count < 0) {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (!_poolingEnabled) {
                return;
            }

            var toCreate = Math.Min(count, _maxSize - _inactiveCount);
            EnsureCapacity(_inactiveCount + toCreate);

            for (var i = 0; i < toCreate; i++) {
                _items[_inactiveCount++] = _createFunc(_context);
            }
        }

        /// <summary>
        /// 返却済みの要素をすべて破棄する
        /// </summary>
        public void Clear() => Clear(clearActive: false);

        /// <summary>
        /// 管理対象の要素を破棄する
        /// </summary>
        /// <param name="clearActive">貸し出し中の要素も破棄するか</param>
        public void Clear(bool clearActive) {
            while (_inactiveCount > 0) {
                var item = _items[--_inactiveCount];
                _items[_inactiveCount] = null;
                _actionOnDestroy?.Invoke(_context, item);
            }

            if (!clearActive) {
                return;
            }

            var activeItems = new List<T>(_activeItems);
            _activeItems.Clear();
            foreach (var item in activeItems) {
                _actionOnDestroy?.Invoke(_context, item);
            }
        }

        /// <summary>
        /// 要素が貸し出し中または返却済みかを調べる
        /// </summary>
        /// <param name="element">調べる要素</param>
        public bool Contains(T element) => element != null && (_activeItems.Contains(element) || ContainsInactive(element));

        /// <summary>
        /// プーリングの有効/無効を切り替え
        /// </summary>
        public void SetPoolingEnabled(bool enabled, bool clearInactive = false) {
            if (_poolingEnabled == enabled) {
                return;
            }

            _poolingEnabled = enabled;

            if (!enabled && clearInactive) {
                Clear();
            }
        }

        /// <summary>
        /// 要素が返却済みかを調べる
        /// </summary>
        /// <param name="element">調べる要素</param>
        private bool ContainsInactive(T element) {
            for (var i = 0; i < _inactiveCount; i++) {
                if (ReferenceEquals(_items[i], element)) {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 要素の再確保
        /// </summary>
        private void EnsureCapacity(int required) {
            if (required <= _items.Length) {
                return;
            }

            var newSize = _items.Length == 0 ? 4 : _items.Length * 2;
            if (newSize < required) {
                newSize = required;
            }

            if (newSize > _maxSize) {
                newSize = _maxSize;
            }

            if (newSize <= _items.Length) {
                return;
            }

            var newArray = new T[newSize];
            if (_inactiveCount > 0) {
                Array.Copy(_items, newArray, _inactiveCount);
            }

            _items = newArray;
        }
    }
}
