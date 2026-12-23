using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;

namespace GameFramework {
    /// <summary>Dictionary の変更差分を通知するコレクション</summary>
    /// <remarks>変更を即時反映し、通知中の変更も変更順に配信する。操作と購読は同じスレッドで行う</remarks>
    /// <typeparam name="TKey">キーの型</typeparam>
    /// <typeparam name="TValue">値の型</typeparam>
    public sealed class ObservableDictionary<TKey, TValue> : IReadOnlyObservableDictionary<TKey, TValue> where TKey : notnull {
        private readonly Dictionary<TKey, TValue> _items;
        private readonly ObservableEvent<ObservableCollectionChange<KeyValuePair<TKey, TValue>>> _changes = new();

        /// <inheritdoc/>
        public int Count => _items.Count;
        /// <inheritdoc/>
        public IEnumerable<TKey> Keys => _items.Keys;
        /// <inheritdoc/>
        public IEnumerable<TValue> Values => _items.Values;
        /// <inheritdoc/>
        public TValue this[TKey key] {
            get => _items[key];
            set {
                if (!_items.TryGetValue(key, out var oldValue)) {
                    Add(key, value);
                    return;
                }

                _items[key] = value;
                _changes.Invoke(new(NotifyCollectionChangedAction.Replace, oldItem: new(key, oldValue), newItem: new(key, value)));
            }
        }

        /// <summary>空のコレクションを作成する</summary>
        /// <param name="comparer">キーの等価性比較に使う比較子</param>
        public ObservableDictionary(IEqualityComparer<TKey> comparer = null) {
            _items = new Dictionary<TKey, TValue>(comparer);
        }

        /// <inheritdoc/>
        public IDisposable Subscribe(Action<ObservableCollectionChange<KeyValuePair<TKey, TValue>>> listener) => _changes.Subscribe(listener);

        /// <inheritdoc/>
        public bool ContainsKey(TKey key) => _items.ContainsKey(key);

        /// <inheritdoc/>
        public bool TryGetValue(TKey key, out TValue value) => _items.TryGetValue(key, out value);

        /// <summary>キーと値を追加する</summary>
        /// <param name="key">追加するキー</param>
        /// <param name="value">追加する値</param>
        public void Add(TKey key, TValue value) {
            _items.Add(key, value);
            _changes.Invoke(new(NotifyCollectionChangedAction.Add, newItem: new(key, value)));
        }

        /// <summary>キーが未登録の場合にキーと値を追加する</summary>
        /// <param name="key">追加するキー</param>
        /// <param name="value">追加する値</param>
        public bool TryAdd(TKey key, TValue value) {
            if (!_items.TryAdd(key, value)) {
                return false;
            }

            _changes.Invoke(new(NotifyCollectionChangedAction.Add, newItem: new(key, value)));
            return true;
        }

        /// <summary>キーと値を削除する</summary>
        /// <param name="key">削除するキー</param>
        public bool Remove(TKey key) {
            if (!_items.Remove(key, out var value)) {
                return false;
            }

            _changes.Invoke(new(NotifyCollectionChangedAction.Remove, oldItem: new(key, value)));
            return true;
        }

        /// <summary>すべての要素を削除してリセットを通知する</summary>
        public void Clear() {
            if (_items.Count == 0) {
                return;
            }

            _items.Clear();
            _changes.Invoke(new(NotifyCollectionChangedAction.Reset));
        }

        /// <inheritdoc/>
        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => _items.GetEnumerator();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
