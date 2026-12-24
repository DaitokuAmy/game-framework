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

    /// <summary>
    /// 2 個の値を通知するイベントの購読を提供する
    /// </summary>
    /// <typeparam name="T1">1 番目の通知値の型</typeparam>
    /// <typeparam name="T2">2 番目の通知値の型</typeparam>
    public interface IReadOnlyObservableEvent<out T1, out T2> {
        /// <summary>
        /// イベント通知を購読する
        /// </summary>
        /// <param name="listener">通知値を受け取る処理</param>
        /// <returns>購読解除用ハンドル</returns>
        IDisposable Subscribe(Action<T1, T2> listener);
    }

    /// <summary>
    /// 3 個の値を通知するイベントの購読を提供する
    /// </summary>
    /// <typeparam name="T1">1 番目の通知値の型</typeparam>
    /// <typeparam name="T2">2 番目の通知値の型</typeparam>
    /// <typeparam name="T3">3 番目の通知値の型</typeparam>
    public interface IReadOnlyObservableEvent<out T1, out T2, out T3> {
        /// <summary>
        /// イベント通知を購読する
        /// </summary>
        /// <param name="listener">通知値を受け取る処理</param>
        /// <returns>購読解除用ハンドル</returns>
        IDisposable Subscribe(Action<T1, T2, T3> listener);
    }

    /// <summary>
    /// 4 個の値を通知するイベントの購読を提供する
    /// </summary>
    /// <typeparam name="T1">1 番目の通知値の型</typeparam>
    /// <typeparam name="T2">2 番目の通知値の型</typeparam>
    /// <typeparam name="T3">3 番目の通知値の型</typeparam>
    /// <typeparam name="T4">4 番目の通知値の型</typeparam>
    public interface IReadOnlyObservableEvent<out T1, out T2, out T3, out T4> {
        /// <summary>
        /// イベント通知を購読する
        /// </summary>
        /// <param name="listener">通知値を受け取る処理</param>
        /// <returns>購読解除用ハンドル</returns>
        IDisposable Subscribe(Action<T1, T2, T3, T4> listener);
    }

    /// <summary>
    /// 5 個の値を通知するイベントの購読を提供する
    /// </summary>
    /// <typeparam name="T1">1 番目の通知値の型</typeparam>
    /// <typeparam name="T2">2 番目の通知値の型</typeparam>
    /// <typeparam name="T3">3 番目の通知値の型</typeparam>
    /// <typeparam name="T4">4 番目の通知値の型</typeparam>
    /// <typeparam name="T5">5 番目の通知値の型</typeparam>
    public interface IReadOnlyObservableEvent<out T1, out T2, out T3, out T4, out T5> {
        /// <summary>
        /// イベント通知を購読する
        /// </summary>
        /// <param name="listener">通知値を受け取る処理</param>
        /// <returns>購読解除用ハンドル</returns>
        IDisposable Subscribe(Action<T1, T2, T3, T4, T5> listener);
    }
}
