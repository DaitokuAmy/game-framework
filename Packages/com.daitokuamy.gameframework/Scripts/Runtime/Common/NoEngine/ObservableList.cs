using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;

namespace GameFramework {
    /// <summary>List の変更差分を通知するコレクション</summary>
    /// <remarks>変更を即時反映し、通知中の変更も変更順に配信する。操作と購読は同じスレッドで行う</remarks>
    /// <typeparam name="T">要素の型</typeparam>
    public sealed class ObservableList<T> : IReadOnlyObservableList<T> {
        private readonly List<T> _items;
        private readonly ObservableEvent<ObservableCollectionChange<T>> _changes = new();

        /// <inheritdoc/>
        public int Count => _items.Count;
        /// <inheritdoc/>
        public T this[int index] {
            get => _items[index];
            set {
                var oldItem = _items[index];
                _items[index] = value;
                _changes.Invoke(new(NotifyCollectionChangedAction.Replace, oldItem: oldItem, newItem: value, index: index));
            }
        }

        /// <summary>空のコレクションを作成する</summary>
        public ObservableList() {
            _items = new List<T>();
        }

        /// <inheritdoc/>
        public IDisposable Subscribe(Action<ObservableCollectionChange<T>> listener) => _changes.Subscribe(listener);

        /// <summary>末尾に要素を追加する</summary>
        /// <param name="item">対象の要素</param>
        /// <param name="item">追加する要素</param>
        public void Add(T item) {
            Insert(_items.Count, item);
        }

        /// <summary>指定位置に要素を挿入する</summary>
        /// <param name="index">対象の位置</param>
        /// <param name="item">対象の要素</param>
        /// <param name="index">挿入位置</param>
        /// <param name="item">挿入する要素</param>
        public void Insert(int index, T item) {
            _items.Insert(index, item);
            _changes.Invoke(new(NotifyCollectionChangedAction.Add, newItem: item, index: index));
        }

        /// <summary>最初に一致する要素を削除する</summary>
        /// <param name="item">対象の要素</param>
        /// <param name="item">削除する要素</param>
        public bool Remove(T item) {
            var index = _items.IndexOf(item);
            if (index < 0) {
                return false;
            }

            RemoveAt(index);
            return true;
        }

        /// <summary>指定位置の要素を削除する</summary>
        /// <param name="index">対象の位置</param>
        /// <param name="index">削除位置</param>
        public void RemoveAt(int index) {
            var item = _items[index];
            _items.RemoveAt(index);
            _changes.Invoke(new(NotifyCollectionChangedAction.Remove, oldItem: item, index: index));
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
