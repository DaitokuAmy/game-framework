using System.Collections.Generic;

namespace GameFramework {
    /// <summary>HashSet の参照と変更の購読を提供する</summary>
    /// <typeparam name="T">要素の型</typeparam>
    public interface IReadOnlyObservableHashSet<T> : IReadOnlyCollection<T>, IReadOnlyObservableEvent<ObservableCollectionChange<T>> {
        /// <summary>要素が含まれているかを返す</summary>
        /// <param name="item">検索する要素</param>
        bool Contains(T item);
    }
}
