using System.Collections.Generic;

namespace GameFramework {
    /// <summary>List の参照と変更の購読を提供する</summary>
    /// <typeparam name="T">要素の型</typeparam>
    public interface IReadOnlyObservableList<T> : IReadOnlyList<T>, IReadOnlyObservableEvent<ObservableCollectionChange<T>> {
    }
}
