using System.Threading;
using Cysharp.Threading.Tasks;

namespace GameFramework {
    /// <summary>
    /// AsyncOperationHandle用の拡張メソッド
    /// </summary>
    public static class AsyncOperationHandleExtensions {
        /// <summary>操作の完了を待機する</summary>
        public static UniTask ToUniTask(this AsyncOperationHandle handle, CancellationToken cancellationToken = default) {
            if (cancellationToken.IsCancellationRequested) {
                return UniTask.FromCanceled(cancellationToken);
            }

            return WaitAsync(handle).AttachExternalCancellation(cancellationToken);
        }

        /// <summary>
        /// Awaiterの取得
        /// </summary>
        public static AsyncOperationHandleAwaiter GetAwaiter(this AsyncOperationHandle source) {
            return new AsyncOperationHandleAwaiter(source);
        }

        /// <summary>
        /// Awaiterの取得
        /// </summary>
        public static AsyncOperationHandleAwaiter<T> GetAwaiter<T>(this AsyncOperationHandle<T> source) {
            return new AsyncOperationHandleAwaiter<T>(source);
        }

        /// <summary>操作の完了または例外を取得する</summary>
        private static async UniTask WaitAsync(AsyncOperationHandle handle) {
            await handle;
        }
    }
}
