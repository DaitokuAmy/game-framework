using System;

namespace GameFramework {
    /// <summary>
    /// 現在値の参照と変更通知の購読を提供する読み取り専用プロパティ
    /// </summary>
    /// <typeparam name="T">値の型</typeparam>
    public interface IReadOnlyObservableProperty<out T> {
        /// <summary>現在値</summary>
        T Value { get; }

        /// <summary>
        /// 値の変更通知を購読する
        /// 購読時に現在値が同期的に通知される
        /// </summary>
        /// <param name="listener">値を受け取る処理</param>
        /// <returns>購読解除用ハンドル</returns>
        IDisposable Subscribe(Action<T> listener);
    }
}
