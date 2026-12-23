using System;
using UnityEngine;

namespace GameFramework.AssetSystem {
    /// <summary>
    /// アセット読み込み結果のハンドル
    /// </summary>
    public interface IAssetLoadHandle<TAsset> : IDisposable
        where TAsset : UnityEngine.Object {
        /// <summary>読み込みが完了したか</summary>
        bool IsDone { get; }

        /// <summary>読み込み失敗時の例外</summary>
        Exception Exception { get; }

        /// <summary>読み込み結果</summary>
        TAsset Asset { get; }

        /// <summary>有効なハンドルか</summary>
        bool IsValid { get; }

        /// <summary>
        /// 解放処理
        /// </summary>
        void Release();
    }
}
