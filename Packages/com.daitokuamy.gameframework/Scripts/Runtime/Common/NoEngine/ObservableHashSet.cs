using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;

namespace GameFramework {
    /// <summary>HashSet の変更差分を通知するコレクション</summary>
    /// <remarks>変更を即時反映し、通知中の変更も変更順に配信する。操作と購読は同じスレッドで行う</remarks>
    /// <typeparam name="T">要素の型</typeparam>
    public sealed class ObservableHashSet<T> : IReadOnlyObservableHashSet<T> {
        private readonly HashSet<T> _items;
        private readonly ObservableEvent<ObservableCollectionChange<T>> _changes = new();

        /// <inheritdoc/>
        public int Count => _items.Count;

        /// <summary>空のコレクションを作成する</summary>
        /// <param name="comparer">要素の等価性比較に使う比較子</param>
        public ObservableHashSet(IEqualityComparer<T> comparer = null) {
            _items = new HashSet<T>(comparer);
        }

        /// <inheritdoc/>
        public IDisposable Subscribe(Action<ObservableCollectionChange<T>> listener) => _changes.Subscribe(listener);

        /// <inheritdoc/>
        public bool Contains(T item) => _items.Contains(item);

        /// <summary>未登録の要素を追加する</summary>
        /// <param name="item">対象の要素</param>
        /// <param name="item">追加する要素</param>
        public bool Add(T item) {
            if (!_items.Add(item)) {
                return false;
            }

            _changes.Invoke(new(NotifyCollectionChangedAction.Add, newItem: item));
            return true;
        }

        /// <summary>要素を削除する</summary>
        /// <param name="item">対象の要素</param>
        /// <param name="item">削除する要素</param>
        public bool Remove(T item) {
            if (!_items.TryGetValue(item, out var storedItem) || !_items.Remove(storedItem)) {
                return false;
            }

            _changes.Invoke(new(NotifyCollectionChangedAction.Remove, oldItem: storedItem));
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
        public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
