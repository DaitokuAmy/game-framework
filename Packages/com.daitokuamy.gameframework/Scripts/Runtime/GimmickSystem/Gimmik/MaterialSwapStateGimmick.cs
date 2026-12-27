using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.GimmickSystem {
    /// <summary>
    /// ステートごとにRendererのマテリアルを差し替えるギミック
    /// </summary>
    public sealed class MaterialSwapStateGimmick : StateGimmickBase<MaterialSwapStateGimmick.StateInfo> {
        /// <summary>
        /// ステートに設定するマテリアル
        /// </summary>
        [Serializable]
        public sealed class StateInfo : StateInfoBase {
            [Tooltip("差し替えるマテリアル。未設定の場合は初期マテリアルに戻す")]
            public Material material;
        }

        [SerializeField, Tooltip("差し替え対象のRendererとマテリアルスロット")]
        private RendererMaterial _target;

        private readonly List<Material> _materials = new();

        private Material _originalMaterial;
        private bool _hasOriginalMaterial;

        /// <inheritdoc/>
        protected override void InitializeInternal() {
            base.InitializeInternal();
            _hasOriginalMaterial = TryGetMaterials();
            if (_hasOriginalMaterial) {
                _originalMaterial = _materials[_target.materialIndex];
            }
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            ApplyMaterial(_originalMaterial);
            _materials.Clear();
            base.DisposeInternal();
        }

        /// <inheritdoc/>
        protected override void ChangeState(StateInfo prev, StateInfo current, bool immediate) {
            var material = current?.material;
            ApplyMaterial(material != null ? material : _originalMaterial);
        }

        /// <summary>
        /// 現在のマテリアルを取得し、対象のスロットが存在するか確認する
        /// </summary>
        private bool TryGetMaterials() {
            if (_target.renderer == null || _target.materialIndex < 0) {
                return false;
            }

            _target.renderer.GetSharedMaterials(_materials);
            return _target.materialIndex < _materials.Count;
        }

        /// <summary>
        /// 対象のスロットだけにマテリアルを設定する
        /// </summary>
        /// <param name="material">設定するマテリアル</param>
        private void ApplyMaterial(Material material) {
            if (!_hasOriginalMaterial || !TryGetMaterials()) {
                return;
            }

            _materials[_target.materialIndex] = material;
            _target.renderer.SetSharedMaterials(_materials);
        }
    }
}
