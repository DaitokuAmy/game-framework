using System;
using System.Collections;
using System.Runtime.ExceptionServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace GameFramework.AssetSystem {
    /// <summary>
    /// シーン読み込み結果
    /// </summary>
    public interface ISceneProcess : IEnumerator {
        /// <summary>読み込みが完了したか</summary>
        bool IsDone { get; }

        /// <summary>読み込み失敗時の例外</summary>
        Exception Exception { get; }

        /// <summary>読み込み結果</summary>
        Scene Scene { get; }
        /// <summary>有効な結果か</summary>
        bool IsValid { get; }

        /// <summary>
        /// シーンをアクティブ化
        /// </summary>
        AsyncOperationHandle ActivateAsync();
    }
    /// <summary>シーン読み込みの待機処理</summary>
    public static class SceneProcessExtensions {
        /// <summary>シーンの読み込み完了を待機する</summary>
        public static async UniTask WaitForLoadAsync(this ISceneProcess process, CancellationToken cancellationToken = default) {
            cancellationToken.ThrowIfCancellationRequested();
            if (!process.IsDone) {
                await UniTask.WaitUntil(() => process.IsDone, cancellationToken: cancellationToken);
            }

            if (process.Exception is { } exception) {
                ExceptionDispatchInfo.Capture(exception).Throw();
            }
        }
    }
}
