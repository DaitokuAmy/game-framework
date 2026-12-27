using GameFramework.VfxSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 着弾地点の予告円と発射元からの光線を描くVfx
    /// </summary>
    public sealed class BattleImpactWarningVfxComponent : MonoBehaviour, IVfxComponent {
        private static readonly Color32 DangerColor = new(252, 12, 24, 0);
        private static readonly Color32 CountdownColor = new(255, 84, 4, 0);

        [SerializeField, Tooltip("予告表示に使用するシェーダー")]
        private Shader _shader;

        private DefenseMesh _mesh;
        private Material _material;
        private Vector3 _sourceOffset;
        private float _radius;
        private float _remaining;
        private bool _dirty;
        private bool _playing;

        /// <inheritdoc/>
        bool IVfxComponent.IsPlaying => _playing;

        /// <summary>
        /// 着弾範囲と予告の残り時間を更新する
        /// </summary>
        /// <param name="sourceOffset">着弾地点を基準にした発射元の位置</param>
        /// <param name="radius">着弾範囲の半径</param>
        /// <param name="remaining">予告の残り時間の割合</param>
        public void SetWarning(Vector3 sourceOffset, float radius, float remaining) {
            _sourceOffset = sourceOffset;
            _radius = radius;
            _remaining = remaining;
            _dirty = true;
        }

        /// <inheritdoc/>
        void IVfxComponent.Play() {
            if (_mesh == null) {
                _material = new Material(_shader);
                _mesh = new DefenseMesh(transform, _material, "Impact warning");
            }

            _playing = true;
            DrawWarning();
        }

        /// <inheritdoc/>
        void IVfxComponent.Tick(float deltaTime) {
            if (_dirty) {
                DrawWarning();
            }
        }

        /// <inheritdoc/>
        void IVfxComponent.Stop() => Clear();

        /// <inheritdoc/>
        void IVfxComponent.StopImmediate() => Clear();

        /// <inheritdoc/>
        void IVfxComponent.SetSpeed(float speed) {
        }

        /// <inheritdoc/>
        void IVfxComponent.SetLodLevel(int level) {
        }

        /// <summary>
        /// 着弾地点を原点として予告を描画する
        /// </summary>
        private void DrawWarning() {
            if (_radius > 0.0f) {
                _mesh.Ring(Vector3.zero, _radius, 0.14f, DangerColor);
                _mesh.Ring(Vector3.zero, _radius * _remaining, 0.06f, CountdownColor);
                _mesh.Beam(_sourceOffset, Vector3.zero, 0.022f, DangerColor);
            }

            _mesh.Submit();
            _dirty = false;
        }

        /// <summary>
        /// 表示とプール返却前の状態を消去する
        /// </summary>
        private void Clear() {
            _playing = false;
            _dirty = false;
            _radius = 0.0f;
            _mesh?.Submit();
        }

        /// <summary>
        /// 描画用メッシュとマテリアルを解放する
        /// </summary>
        private void OnDestroy() {
            _mesh?.Dispose();
            Destroy(_material);
        }
    }
}
