using UnityEngine;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Editorのメッシュプレビューに必要な読み取り専用の情報を提供する
    /// </summary>
    internal interface IAvatarPreviewResolver : AvatarComponent.IResolver {
        /// <summary>プレビュー用に表示を複製するPrefab</summary>
        GameObject Prefab { get; }
        /// <summary>装備の配置先を上書きするロケーター名</summary>
        string ParentLocatorName { get; }
    }
}
