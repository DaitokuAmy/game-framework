using System.Collections.Generic;
using System.Linq;
using Unity.Burst;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Experimental.Animations;
using UnityEngine.Playables;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Bodyの骨制御クラス
    /// </summary>
    public sealed class BoneComponent : SerializedActorBodyComponent {
        /// <summary>
        /// Job本体
        /// </summary>
        [BurstCompile]
        public struct AnimationJob : IAnimationJob {
            [ReadOnly]
            public NativeArray<TransformStreamHandle> sourceTransformHandles;
            [ReadOnly]
            public NativeArray<MeshParts.ConstraintMasks> constraintMasksList;
            [ReadOnly]
            public NativeArray<TransformStreamHandle> destinationTransformHandles;

            /// <inheritdoc/>
            void IAnimationJob.ProcessRootMotion(AnimationStream stream) {
            }

            /// <inheritdoc/>
            void IAnimationJob.ProcessAnimation(AnimationStream stream) {
                for (var i = 0; i < sourceTransformHandles.Length; i++) {
                    var masks = constraintMasksList[i];
                    if ((masks & MeshParts.ConstraintMasks.Position) != 0) {
                        var position = sourceTransformHandles[i].GetLocalPosition(stream);
                        destinationTransformHandles[i].SetLocalPosition(stream, position);
                    }

                    if ((masks & MeshParts.ConstraintMasks.Rotation) != 0) {
                        var rotation = sourceTransformHandles[i].GetLocalRotation(stream);
                        destinationTransformHandles[i].SetLocalRotation(stream, rotation);
                    }

                    if ((masks & MeshParts.ConstraintMasks.LocalScale) != 0) {
                        var localScale = sourceTransformHandles[i].GetLocalScale(stream);
                        destinationTransformHandles[i].SetLocalScale(stream, localScale);
                    }
                }
            }
        }

        [SerializeField, Tooltip("骨検索のためのルートとなるTransform")]
        private Transform _boneRoot = default;
        [SerializeField, Tooltip("ルートモーションの基点となるTransform")]
        private Transform _root = default;
        [SerializeField, Tooltip("高さ調整のための基点となるTransform")]
        private Transform _hips = default;
        [SerializeField, Tooltip("AnimationJob登録時の実行オーダー")]
        private ushort _jobSortingOrder = 1500;

        // Animator
        private Animator _animator;
        // Mesh制御用クラス
        private MeshComponent _meshComponent;

        // Constraint用Graph情報
        private PlayableGraph _graph;
        private AnimationScriptPlayable _playable;

        // パラメータを渡すための配列
        private NativeArray<TransformStreamHandle> _sourceTransformHandles;
        private NativeArray<MeshParts.ConstraintMasks> _constraintMasksList;
        private NativeArray<TransformStreamHandle> _destinationTransformHandles;
        
        // 骨の参照カウンタ保持用
        private readonly Dictionary<GameObject, Transform[]> _mergedBones = new();
        private readonly Dictionary<Transform, int> _boneReferenceCounts = new();
        private readonly Dictionary<Transform, Transform> _originalBones = new();

        /// <summary>骨の検索元</summary>
        public Transform BoneRoot => _boneRoot;
        /// <summary>位置基点用のルート骨</summary>
        public Transform Root => _root;
        /// <summary>高さ調整用の腰骨</summary>
        public Transform Hips => _hips;

        /// <summary>実行優先度</summary>
        public override int ExecutionOrder => 15;
        
        /// <summary>
        /// 骨のマージ
        /// </summary>
        /// <param name="target">対象のGameObject</param>
        /// <param name="prefix">マージする際につけるPrefix</param>
        public void MergeBones(GameObject target, string prefix) {
            if (BoneRoot == null) {
                return;
            }

            if (_mergedBones.ContainsKey(target)) {
                Debug.LogWarning($"Already merged bone target. [{target.name}]");
                return;
            }

            // メッシュパーツ情報
            var meshParts = target.GetComponent<MeshParts>();

            // 対象の骨のRootを取得
            var root = meshParts != null ? meshParts.boneRoot : null;
            if (root == null) {
                root = FindTransform(target.transform, BoneRoot.name);
            }

            if (root == null) {
                return;
            }

            // 既に存在する骨の列挙
            var currentBones = BoneRoot.GetComponentsInChildren<Transform>(true)
                .ToLookup(x => x.name);

            // 対象の情報取得
            var renderers = target.GetComponentsInChildren<SkinnedMeshRenderer>(true);

            // Mergeできない
            if (root == null || renderers.Length <= 0) {
                return;
            }

            var bones = root.GetComponentsInChildren<Transform>(true);

            var uniqueBones = meshParts == null
                ? new HashSet<Transform>()
                : meshParts.uniqueBoneInfos.SelectMany(x => x.targetBones).Where(x => x != null).ToHashSet();
            var mappedBones = new Dictionary<Transform, Transform>();
            var originalBones = new Dictionary<Transform, Transform>();
            foreach (var bone in bones) {
                Transform parent = null;
                if (bone.parent != null) {
                    mappedBones.TryGetValue(bone.parent, out parent);
                    if (originalBones.TryGetValue(bone.parent, out var originalParent) && originalParent != null) {
                        parent = originalParent;
                    }
                }

                var candidates = currentBones[bone.name];
                var siblings = candidates.Where(x => parent != null && x.parent == parent).ToArray();
                var match = siblings.Length == 1 ? siblings[0] : candidates.Count() == 1 ? candidates.First() : null;
                if (match == null && candidates.Any()) {
                    throw new System.InvalidOperationException($"Ambiguous bone '{bone.name}' in '{name}'.");
                }

                if (uniqueBones.Contains(bone)) {
                    originalBones.Add(bone, match);
                    mappedBones.Add(bone, bone);
                }
                else {
                    mappedBones.Add(bone, match != null ? match : bone);
                }
            }

            foreach (var pair in originalBones) {
                _originalBones.Add(pair.Key, pair.Value);
                pair.Key.name = $"{prefix}-{pair.Key.name}";
            }

            // 関節を列挙
            var addableBones = new List<Transform>();
            var deletableBones = new List<Transform>();
            var addedBones = new List<Transform>();

            // 既存の骨に含まれている物とそうでないものを分離
            for (var i = bones.Length - 1; i >= 0; i--) {
                var bone = bones[i];

                if (bone == null) {
                    continue;
                }

                var currentBone = mappedBones[bone];
                if (currentBone != bone) {
                    deletableBones.Add(bone);

                    // 別で追加された骨の場合は覚えておく(参照カウンタUP用)
                    if (_boneReferenceCounts.ContainsKey(currentBone)) {
                        addedBones.Add(currentBone);
                    }
                }
                else {
                    addableBones.Add(bone);
                }
            }

            // 骨の追加
            foreach (var addBone in addableBones) {
                if (addBone.parent != null && mappedBones.TryGetValue(addBone.parent, out var parentBone)) {
                    if (parentBone != addBone.parent) {
                        addBone.SetParent(parentBone, false);
                    }
                }
                else if (_originalBones.TryGetValue(addBone, out var originalBone) && originalBone != null) {
                    addBone.SetParent(originalBone.parent, false);
                }
            }

            // Rendererの中身を入れ替える
            var targetBones = new List<Transform>();

            // 対応するCurrentBoneの取得
            Transform GetCurrentBone(Transform targetBone) {
                if (targetBone == null) {
                    return null;
                }

                return mappedBones.TryGetValue(targetBone, out var currentBone) ? currentBone : targetBone;
            }

            foreach (var skinnedMeshRenderer in renderers) {
                // メッシュのデフォーマーになっているTransform
                targetBones.Clear();

                foreach (var targetBone in skinnedMeshRenderer.bones) {
                    var bone = GetCurrentBone(targetBone);

                    // 差し替え対象の骨リストとして列挙し直す
                    targetBones.Add(bone);
                }

                // 骨の参照を差し替える
                skinnedMeshRenderer.bones = targetBones.ToArray();

                // Root骨を差し替える
                var rootBone = GetCurrentBone(skinnedMeshRenderer.rootBone);

                if (rootBone != null) {
                    skinnedMeshRenderer.rootBone = rootBone;
                }
                else {
                    skinnedMeshRenderer.rootBone = BoneRoot;
                }
            }

            // 不要なTransformを削除する
            foreach (var deleteBone in deletableBones) {
                DestroyImmediate(deleteBone.gameObject);
            }

            var referencedBones = new HashSet<Transform>(addableBones.Concat(addedBones));
            foreach (var bone in referencedBones.ToArray()) {
                for (var parent = bone.parent; parent != null; parent = parent.parent) {
                    if (_boneReferenceCounts.ContainsKey(parent)) {
                        referencedBones.Add(parent);
                    }
                }
            }

            var additiveBones = referencedBones.ToArray();

            // 骨参照カウントの更新
            foreach (var bone in additiveBones) {
                _boneReferenceCounts.TryGetValue(bone, out var referenceCount);
                referenceCount++;
                _boneReferenceCounts[bone] = referenceCount;
            }

            // 追加した骨を記憶
            _mergedBones[target] = additiveBones;
        }

        /// <summary>
        /// 骨の削除
        /// </summary>
        public void DeleteBones(GameObject target) {
            if (!_mergedBones.TryGetValue(target, out var additiveBones)) {
                return;
            }

            var unusedBones = new List<Transform>();
            foreach (var additiveBone in additiveBones) {
                // 参照カウンタが無くなったら削除する
                _boneReferenceCounts.TryGetValue(additiveBone, out var referenceCount);

                if (referenceCount <= 1) {
                    _boneReferenceCounts.Remove(additiveBone);
                    _originalBones.Remove(additiveBone);
                    unusedBones.Add(additiveBone);
                }
                else {
                    _boneReferenceCounts[additiveBone] = referenceCount - 1;
                }
            }

            foreach (var bone in unusedBones) {
                if (bone != null) {
                    DestroyImmediate(bone.gameObject);
                }
            }

            // 追加骨情報を削除
            _mergedBones.Remove(target);
        }

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            _animator = Body.GetComponent<Animator>();
            _meshComponent = Body.GetBodyComponent<MeshComponent>();

            if (_meshComponent != null) {
                // Mesh更新時にGraphを再構築
                _meshComponent.RefreshedEvent.Subscribe(BuildGraph).RegisterTo(scope);
            }
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            ClearGraph();
        }

        /// <summary>
        /// グラフの構築
        /// </summary>
        private void BuildGraph() {
            ClearGraph();

            if (_meshComponent == null) {
                return;
            }

            // 追従対象の骨を列挙
            var partsList = _meshComponent.GetMeshPartsList();
            var constraintInfos = new List<(Transform, Transform, MeshParts.ConstraintMasks)>();
            foreach (var parts in partsList) {
                foreach (var info in parts.uniqueBoneInfos) {
                    if (info.constraintMask == 0) {
                        continue;
                    }

                    foreach (var bone in info.targetBones) {
                        if (bone == null) {
                            continue;
                        }

                        var originalBone = GetOriginalBone(bone);
                        if (originalBone == null) {
                            continue;
                        }

                        constraintInfos.Add((originalBone, bone, info.constraintMask));
                    }
                }
            }

            if (constraintInfos.Count <= 0) {
                return;
            }

            // Graph/Outputの生成
            _graph = PlayableGraph.Create($"{nameof(BoneComponent)}({Body.Transform.name})");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(_graph, "Output", _animator);
            output.SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);
            output.SetSortingOrder(_jobSortingOrder);

            // バッファの構築
            _sourceTransformHandles = new NativeArray<TransformStreamHandle>(constraintInfos.Count, Allocator.Persistent);
            _destinationTransformHandles = new NativeArray<TransformStreamHandle>(constraintInfos.Count, Allocator.Persistent);
            _constraintMasksList = new NativeArray<MeshParts.ConstraintMasks>(constraintInfos.Count, Allocator.Persistent);
            for (var i = 0; i < constraintInfos.Count; i++) {
                _sourceTransformHandles[i] = _animator.BindStreamTransform(constraintInfos[i].Item1);
                _destinationTransformHandles[i] = _animator.BindStreamTransform(constraintInfos[i].Item2);
                _constraintMasksList[i] = constraintInfos[i].Item3;
            }

            // Playableの生成
            var job = new AnimationJob {
                sourceTransformHandles = _sourceTransformHandles,
                destinationTransformHandles = _destinationTransformHandles,
                constraintMasksList = _constraintMasksList
            };

            _playable = AnimationScriptPlayable.Create(_graph, job);
            output.SetSourcePlayable(_playable);
            _graph.Play();
        }

        /// <summary>
        /// グラフの削除
        /// </summary>
        private void ClearGraph() {
            if (_sourceTransformHandles.IsCreated) {
                _sourceTransformHandles.Dispose();
            }

            if (_destinationTransformHandles.IsCreated) {
                _destinationTransformHandles.Dispose();
            }

            if (_constraintMasksList.IsCreated) {
                _constraintMasksList.Dispose();
            }

            if (_playable.IsValid()) {
                _playable.Destroy();
            }

            if (_graph.IsValid()) {
                _graph.Destroy();
            }
        }

        /// <summary>
        /// 再帰的にTransformを探す
        /// </summary>
        private Transform FindTransform(Transform parent, string targetName) {
            if (parent.name == targetName) {
                return parent;
            }

            for (var i = 0; i < parent.childCount; i++) {
                var found = FindTransform(parent.GetChild(i), targetName);
                if (found != null) {
                    return found;
                }
            }

            return null;
        }

        /// <summary>
        /// 骨のオリジナルを取得
        /// </summary>
        private Transform GetOriginalBone(Transform bone) {
            return bone != null && _originalBones.TryGetValue(bone, out var originalBone) ? originalBone : null;
        }
    }
}
