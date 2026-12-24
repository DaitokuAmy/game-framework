using UnityEngine;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Mesh結合用のAvatarResolver
    /// </summary>
    public sealed class MeshAvatarResolver : AvatarComponent.IResolver {
        private string _key;
        private GameObject _prefab;
        private string _parentLocatorName;
        private GameObject _partObject;

        /// <inheritdoc/>
        string AvatarComponent.IResolver.Key => _key;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="key">識別キー</param>
        /// <param name="prefab">パーツのPrefab</param>
        /// <param name="parentLocatorName">結合親のロケーター名(未指定でデフォルト)</param>
        public MeshAvatarResolver(string key, GameObject prefab, string parentLocatorName = null) {
            _key = key;
            _prefab = prefab;
            _parentLocatorName = parentLocatorName;
        }

        /// <inheritdoc/>
        void AvatarComponent.IResolver.Setup(ActorBody owner) {
            if (_prefab == null) {
                return;
            }

            _partObject = Object.Instantiate(_prefab);
            var meshController = owner.GetBodyComponent<MeshComponent>();
            meshController.MergeMeshes(_partObject, _key, string.IsNullOrEmpty(_parentLocatorName) ? null : owner.Locators[_parentLocatorName]);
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
