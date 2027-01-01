using System.Collections.Specialized;

namespace GameFramework {
    /// <summary>コレクションの単一要素の差分または全体のリセット</summary>
    /// <remarks>Reset は Clear による全要素の削除を表す。差分を適用する購読側も全要素を削除する</remarks>
    /// <typeparam name="T">要素の型</typeparam>
    public readonly struct ObservableCollectionChange<T> {
        /// <summary>追加、置換、削除、またはリセット</summary>
        public NotifyCollectionChangedAction Action { get; }
        /// <summary>置換または削除の対象になった要素</summary>
        public T OldItem { get; }
        /// <summary>追加または置換された要素</summary>
        public T NewItem { get; }
        /// <summary>リスト内の変更位置。位置を持たない変更では -1</summary>
        public int Index { get; }

        /// <summary>差分を作成する</summary>
        /// <param name="action">変更種別</param>
        /// <param name="oldItem">変更前の要素</param>
        /// <param name="newItem">変更後の要素</param>
        /// <param name="index">変更位置。位置がない場合は -1</param>
        internal ObservableCollectionChange(NotifyCollectionChangedAction action, T oldItem = default, T newItem = default, int index = -1) {
            Action = action;
            OldItem = oldItem;
            NewItem = newItem;
            Index = index;
        }
    }
}
