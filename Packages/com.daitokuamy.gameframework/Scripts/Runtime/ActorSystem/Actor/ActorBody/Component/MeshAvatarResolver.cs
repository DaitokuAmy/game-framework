using UnityEngine;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Mesh結合用のAvatarResolver
    /// </summary>
    public sealed class MeshAvatarResolver : AvatarComponent.IResolver<GameObject>, IAvatarPreviewResolver {
        private string _key;
        private GameObject _prefab;
        private string _parentLocatorName;
        private GameObject _partObject;

        /// <inheritdoc/>
        string AvatarComponent.IResolver.Key => _key;
        /// <inheritdoc/>
        GameObject IAvatarPreviewResolver.Prefab => _prefab;
        /// <inheritdoc/>
        string IAvatarPreviewResolver.ParentLocatorName => _parentLocatorName;

        /// <summary>
        /// 型付きの変更時に初期化するResolverを生成する
        /// </summary>
        public MeshAvatarResolver() {
        }

        /// <summary>
        /// 結合するPrefabと親ロケーターを指定する
        /// </summary>
        /// <param name="key">識別キー</param>
        /// <param name="prefab">パーツのPrefab</param>
        /// <param name="parentLocatorName">結合先を上書きするロケーター名。未指定の場合はスロット直下</param>
        public MeshAvatarResolver(string key, GameObject prefab, string parentLocatorName = null) {
            _key = key;
            _prefab = prefab;
            _parentLocatorName = parentLocatorName;
        }

        /// <inheritdoc/>
        void AvatarComponent.IResolver<GameObject>.Initialize(string key, GameObject value) {
            _key = key;
            _prefab = value;
        }

        /// <inheritdoc/>
        void AvatarComponent.IResolver.Setup(ActorBody owner) {
            if (_prefab == null) {
                return;
            }

            var slot = owner.GetBodyComponent<AvatarComponent>()?.GetSlot(_key);
            var parent = string.IsNullOrEmpty(_parentLocatorName) ? slot?.transform : owner.Locators[_parentLocatorName];
            var meshController = owner.GetBodyComponent<MeshComponent>();
            var partObject = Object.Instantiate(_prefab, parent, false);
            try {
                meshController.MergeMeshes(partObject, _key, parent);
                _partObject = partObject;
            }
            catch {
                Object.DestroyImmediate(partObject);
                throw;
            }
        }

        /// <inheritdoc/>
        void AvatarComponent.IResolver.Cleanup(ActorBody owner) {
            if (_partObject == null) {
                return;
            }

            var meshController = owner.GetBodyComponent<MeshComponent>();
            meshController.DeleteMergedMeshes(_partObject);
            _partObject = null;
        }
    }
}
