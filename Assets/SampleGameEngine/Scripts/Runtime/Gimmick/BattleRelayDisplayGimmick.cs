using GameFramework.GimmickSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 中継機の浮遊、発光、信号と破壊表示を管理する
    /// </summary>
    public sealed class BattleRelayDisplayGimmick : Gimmick {
        private static readonly int IntegrityId = Shader.PropertyToID("_Integrity");
        private static readonly Color32 Steel = new(32, 47, 72, 255);
        private static readonly Color32 Amber = new(255, 84, 4, 0);
        private static readonly Color32 Red = new(252, 12, 24, 0);
        private static readonly Color32 Cyan = new(8, 210, 245, 0);

        [SerializeField, Tooltip("中継機の台座")]
        private MeshRenderer _dock;
        [SerializeField, Tooltip("浮遊する送信部")]
        private MeshRenderer _transmitter;
        [SerializeField, Tooltip("信号と残骸のシェーダー")]
        private Shader _effectShader;

        private DefenseMesh _effectMesh;
        private Material _effectMaterial;
        private MaterialPropertyBlock _properties;
        private int _integrity;
        private float _elapsed;
        private float? _wreckProgress;
        private bool _wreckChanged;

        /// <summary>
        /// 耐久に応じて中継機の発光を更新する
        /// </summary>
        /// <param name="integrity">中継機の残り耐久率</param>
        public void SetIntegrity(int integrity) {
            _integrity = integrity;
            _properties.SetFloat(IntegrityId, integrity * 0.01f);
            _dock.SetPropertyBlock(_properties);
            _transmitter.SetPropertyBlock(_properties);
        }

        /// <summary>
        /// 通常表示と破壊表示を切り替える
        /// </summary>
        /// <param name="progress">破壊演出の進行率。通常表示の場合はnull</param>
        public void SetWreckProgress(float? progress) {
            _wreckChanged = true;
            _wreckProgress = progress;
            _dock.enabled = !progress.HasValue;
            _transmitter.enabled = !progress.HasValue;
        }

        /// <inheritdoc/>
        protected override void InitializeInternal() {
            _properties = new MaterialPropertyBlock();
            _effectMaterial = new Material(_effectShader);
            _effectMesh = new DefenseMesh(transform, _effectMaterial, "Relay effects");
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            _effectMesh?.Dispose();
            Destroy(_effectMaterial);
        }

        /// <inheritdoc/>
        protected override void LateUpdateInternal(float deltaTime) {
            if (_wreckProgress is float progress) {
                if (_wreckChanged) {
                    DrawWreck(progress);
                    _effectMesh.Submit();
                    _wreckChanged = false;
                }

                return;
            }

            _elapsed += deltaTime;
            var height = Mathf.Sin(_elapsed * 2.4f) * 0.065f;
            _transmitter.transform.SetLocalPositionAndRotation(Vector3.up * height, Quaternion.Euler(0.0f, _elapsed * 37.0f, 0.0f));
            DrawSignal();
            _effectMesh.Submit();
        }

        /// <summary>
        /// 中継機を基準に信号を描く
        /// </summary>
        private void DrawSignal() {
            var color = _integrity <= 25 ? Red : Cyan;
            var emitter = Vector3.up * 2.9f;
            _effectMesh.Beam(emitter, emitter + Vector3.up * 45.0f, 0.042f, color);
            _effectMesh.Ring(Vector3.up * 0.035f, 1.78f, 0.033f, color, 48);
            var phase = Mathf.Repeat(_elapsed * 0.8f, 1.0f);
            _effectMesh.Ring(emitter + Vector3.up * (0.14f + phase * 1.1f), 0.18f + phase * 0.76f, 0.046f * (1.0f - phase), color);
        }

        /// <summary>
        /// 中継機を基準に残骸と火花を描く
        /// </summary>
        /// <param name="progress">破壊演出の進行率</param>
        private void DrawWreck(float progress) {
            for (var i = 0; i < 24; i++) {
                var direction = Quaternion.Euler(0.0f, i * 137.5f, 0.0f) * Vector3.forward;
                var point = direction * (0.32f + i % 5 * 0.37f) + Vector3.up * 0.08f;
                _effectMesh.Gem(point, Vector3.right * 0.24f, Vector3.up * (0.2f + i % 3 * 0.22f), direction * 0.44f, Steel);
                _effectMesh.Flare(point + Vector3.up * (progress * (1 + i % 5)), 0.22f, Amber);
            }
        }
    }
}
