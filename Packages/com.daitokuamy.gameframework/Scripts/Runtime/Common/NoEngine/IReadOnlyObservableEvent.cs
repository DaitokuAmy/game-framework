using System;

namespace GameFramework {
    /// <summary>
    /// イベント通知の購読を提供する読み取り専用インターフェース
    /// </summary>
    /// <typeparam name="T">通知値の型</typeparam>
    public interface IReadOnlyObservableEvent<out T> {
        /// <summary>
        /// イベント通知を購読する
        /// </summary>
        /// <param name="listener">通知値を受け取る処理</param>
        /// <returns>購読解除用ハンドル</returns>
        IDisposable Subscribe(Action<T> listener);
    }
}
