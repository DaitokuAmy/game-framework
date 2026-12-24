using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using UnityEngine.Animations;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Mesh制御クラス
    /// </summary>
    public sealed class MeshComponent : ActorBodyComponent {
        /// <summary>
        /// 追加したメッシュに関係する情報
        /// </summary>
        private class MergedInfo {
            /// <summary>追加時のGameObject</summary>
            public GameObject Target;
            /// <summary>メッシュパーツ</summary>
            public MeshParts MeshParts;
        }

        private readonly ObservableEvent _refreshedEvent = new();
        private readonly ObservableEvent<GameObject> _addedPartsEvent = new();
        private readonly ObservableEvent<GameObject> _removedPartsEvent = new();
        private readonly ObservableEvent<MeshParts> _addedMeshPartsEvent = new();
        private readonly ObservableEvent<MeshParts> _removedMeshPartsEvent = new();

        // 依存コンポーネント
        private Animator _animator;
        private BoneComponent _boneComponent;

        // メッシュを追加する場所
        private Transform _additiveMeshRoot;
        // 追加したメッシュの情報
        private Dictionary<GameObject, MergedInfo> _mergedInfos = new();

        /// <summary>Bodyの表示状態</summary>
        public bool IsVisible {
            get => Body.IsVisible;
            set => Body.IsVisible = value;
        }
        /// <summary>更新通知</summary>
        public IReadOnlyObservableEvent RefreshedEvent => _refreshedEvent;
        /// <summary>Partsの追加通知</summary>
        public IReadOnlyObservableEvent<GameObject> AddedPartsEvent => _addedPartsEvent;
        /// <summary>Partsの削除通知</summary>
        public IReadOnlyObservableEvent<GameObject> RemovedPartsEvent => _removedPartsEvent;
        /// <summary>MeshPartsの追加通知</summary>
        public IReadOnlyObservableEvent<MeshParts> AddedMeshPartsEvent => _addedMeshPartsEvent;
        /// <summary>MeshPartsの削除通知</summary>
        public IReadOnlyObservableEvent<MeshParts> RemovedMeshPartsEvent => _removedMeshPartsEvent;

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            _animator = Body.GetComponent<Animator>();
            _boneComponent = Body.GetBodyComponent<BoneComponent>();

            // 追加Mesh用の箱を作る
            _additiveMeshRoot = new GameObject("AdditiveMeshRoot").transform;
            _additiveMeshRoot.gameObject.layer = Body.GameObject.layer;
            _additiveMeshRoot.SetParent(Body.Transform, false);
}

        /// <summary>
        /// GameObjectのMeshをマージする
        /// </summary>
        /// <param name="target">Meshを含むGameObject</param>
        /// <param name="prefix">骨をマージする際につけるPrefix</param>
        /// <param name="overrideParent">上書き用結合先のTransform親</param>
        public void MergeMeshes(GameObject target, string prefix, Transform overrideParent = null) {
            // 追加済み
            if (_mergedInfos.ContainsKey(target)) {
                Debug.LogWarning($"Already merged target. [{target.name}]");
                return;
            }

            // Layerを同じにする
            GameObjectUtility.SetLayer(target, _additiveMeshRoot.gameObject.layer);

            // 骨のマージ
            if (_boneComponent != null) {
                _boneComponent.MergeBones(target, prefix);
            }

            // ターゲットを移動させる
            target.transform.SetParent(overrideParent != null ? overrideParent : _additiveMeshRoot, false);
            target.transform.localPosition = Vector3.zero;
            target.transform.localRotation = Quaternion.identity;
            target.transform.localScale = Vector3.one;

            // メッシュ情報をキャッシュ
            var meshParts = target.GetComponent<MeshParts>();
            _mergedInfos[target] = new MergedInfo {
                Target = target,
                MeshParts = meshParts,
            };

            // AnimatorのRebind
            if (_animator != null) {
                _animator.UnbindAllStreamHandles();
                _animator.Rebind();
            }

            // 更新通知
            if (meshParts != null) {
                _addedMeshPartsEvent.Invoke(meshParts);
            }

            _addedPartsEvent.Invoke(target);
            _refreshedEvent.Invoke();
            Body.NotifyCompositionChanged();
        }

        /// <summary>
        /// Merge済みのMeshを削除する
        /// </summary>
        /// <param name="target">Merge済みなGameObject</param>
        public void DeleteMergedMeshes(GameObject target) {
            if (!_mergedInfos.TryGetValue(target, out var mergedInfo)) {
                Debug.LogWarning($"Not merged target. [{target.name}]");
                return;
            }

            // 骨の削除
            if (_boneComponent != null) {
                _boneComponent.DeleteBones(mergedInfo.Target);
            }
            
            // キャッシュクリア
            _mergedInfos.Remove(target);

            // AnimatorのRebind
            if (_animator != null) {
                _animator.UnbindAllStreamHandles();
                _animator.Rebind();
            }

            // 削除通知
            if (mergedInfo.MeshParts != null) {
                _removedMeshPartsEvent.Invoke(mergedInfo.MeshParts);
            }

            _removedPartsEvent.Invoke(target);
            // 追加したメッシュの削除
            UnityEngine.Object.DestroyImmediate(target.gameObject);
            // 更新通知
            _refreshedEvent.Invoke();
            Body.NotifyCompositionChanged();
        }

        /// <summary>
        /// 所持しているMeshPartsのリスト
        /// </summary>
        public MeshParts[] GetMeshPartsList() {
            return _mergedInfos
                .Select(x => x.Value.MeshParts)
                .Where(x => x != null)
                .ToArray();
        }

        /// <summary>
        /// レイヤーの設定（管理対象のRenderer全て）
        /// </summary>
        /// <param name="layer">設定するレイヤー</param>
        public void SetLayer(int layer) {
            foreach (var renderer in Body.GetComponentsInChildren<Renderer>(true)) {
                renderer.gameObject.layer = layer;
            }
        }

    }
}
