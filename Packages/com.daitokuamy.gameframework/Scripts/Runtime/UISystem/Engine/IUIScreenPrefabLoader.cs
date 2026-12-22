using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// UI Engine が使用する Prefab の取得と参照の解放を行う
    /// </summary>
    public interface IUIScreenPrefabLoader {
        /// <summary>
        /// 指定された ID の Prefab を取得する
        /// </summary>
        UniTask<GameObject> LoadAsync(string assetId, CancellationToken cancellationToken);

        /// <summary>
        /// 成功したロードの参照を一つ解放する
        /// </summary>
        void Unload(string assetId);
    }
}
