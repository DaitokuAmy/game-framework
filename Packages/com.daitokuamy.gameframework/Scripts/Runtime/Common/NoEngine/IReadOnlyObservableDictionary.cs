using System.Collections.Generic;

namespace GameFramework {
    /// <summary>Dictionary の参照と変更の購読を提供する</summary>
    /// <typeparam name="TKey">キーの型</typeparam>
    /// <typeparam name="TValue">値の型</typeparam>
    public interface IReadOnlyObservableDictionary<TKey, TValue> : IReadOnlyDictionary<TKey, TValue>, IReadOnlyObservableEvent<ObservableCollectionChange<KeyValuePair<TKey, TValue>>> where TKey : notnull {
    }
}
