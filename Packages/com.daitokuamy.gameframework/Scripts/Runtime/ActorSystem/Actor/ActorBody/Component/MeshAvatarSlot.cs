using UnityEngine;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// 初期状態で素体に結合するメッシュを定義する
    /// </summary>
    public sealed class MeshAvatarSlot : AvatarSlot {
        [SerializeField, Tooltip("初期表示するPrefab。未設定の場合は空のスロット")]
        private GameObject _defaultPrefab;
        [SerializeField, Tooltip("初期Prefabの結合先。未設定の場合はスロット直下")]
        private string _parentLocatorName;

        /// <inheritdoc/>
        public override AvatarComponent.IResolver CreateDefaultResolver() {
            return CreateMeshResolver(_defaultPrefab);
        }

        /// <summary>
        /// スロットの配置先を使って指定のPrefabを結合するResolverを作る
        /// </summary>
        /// <param name="prefab">結合するPrefab。空にする場合はnull</param>
        internal IAvatarPreviewResolver CreateMeshResolver(GameObject prefab) {
            return prefab == null ? null : new MeshAvatarResolver(Key, prefab, _parentLocatorName);
        }
    }
}
