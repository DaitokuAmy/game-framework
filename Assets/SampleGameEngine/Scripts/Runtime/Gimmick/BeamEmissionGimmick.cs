using GameFramework.GimmickSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 照射中の銃口発光を武器インスタンスごとに制御する
    /// </summary>
    public sealed class BeamEmissionGimmick : StateGimmick {
        /// <summary>通常の発光状態</summary>
        public const string IdleState = "Idle";
        /// <summary>発光を繰り返す照射状態</summary>
        public const string EmittingState = "Emitting";

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly string[] States = { IdleState, EmittingState };

        [SerializeField, Tooltip("銃口のマテリアル枠を持つRenderer")]
        private Renderer _renderer;
        [SerializeField, Min(0), Tooltip("銃口のマテリアル枠の番号")]
        private int _materialIndex;
        [SerializeField, Min(0.01f), Tooltip("照射中の発光周期")]
        private float _period = 0.24f;
        [SerializeField, Min(1f), Tooltip("発光ピークの倍率")]
        private float _peakMultiplier = 3f;

        private MaterialPropertyBlock _block;
        private Color _idleEmission;
        private float _elapsed;

        /// <inheritdoc/>
        public override string[] StateNames => States;

        /// <inheritdoc/>
        public override void Change(string stateName, bool immediate = false) {
            if ((stateName != IdleState && stateName != EmittingState) || stateName == CurrentStateName) {
                return;
            }

            SetCurrentStateName(stateName);
            _elapsed = 0f;
            ApplyEmission(stateName == EmittingState ? _peakMultiplier : 1f);
        }

        /// <inheritdoc/>
        protected override void InitializeInternal() {
            if (_renderer == null || _materialIndex < 0 || _materialIndex >= _renderer.sharedMaterials.Length) {
                return;
            }

            var material = _renderer.sharedMaterials[_materialIndex];
            if (material == null || !material.HasProperty(EmissionColorId)) {
                return;
            }

            _block = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_block, _materialIndex);
            _idleEmission = _block.HasColor(EmissionColorId) ? _block.GetColor(EmissionColorId) : material.GetColor(EmissionColorId);
        }

        /// <inheritdoc/>
        protected override void LateUpdateInternal(float deltaTime) {
            if (CurrentStateName != EmittingState) {
                return;
            }

            var period = Mathf.Max(0.01f, _period);
            _elapsed = Mathf.Repeat(_elapsed + deltaTime, period);
            var pulse = 0.5f + 0.5f * Mathf.Cos(_elapsed / period * (2f * Mathf.PI));
            ApplyEmission(Mathf.Lerp(1.25f, _peakMultiplier, pulse));
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            Change(IdleState);
        }

        /// <summary>
        /// 非表示になった際に銃口を通常発光へ戻す
        /// </summary>
        private void OnDisable() {
            Change(IdleState);
        }

        /// <summary>
        /// 銃口のマテリアル枠だけに発光倍率を適用する
        /// </summary>
        /// <param name="multiplier">通常発光に対する倍率</param>
        private void ApplyEmission(float multiplier) {
            if (_block == null || _renderer == null) {
                return;
            }

            var color = _idleEmission * multiplier;
            color.a = _idleEmission.a;
            _renderer.GetPropertyBlock(_block, _materialIndex);
            _block.SetColor(EmissionColorId, color);
            _renderer.SetPropertyBlock(_block, _materialIndex);
        }
    }
}
