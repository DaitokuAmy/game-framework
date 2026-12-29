using GameFramework.VfxSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 着弾地点の予告円と発射元からの光線を描くVfx
    /// </summary>
    public sealed class BattleImpactWarningVfxComponent : MonoBehaviour, IVfxComponent {
        /// <summary>予告円に配置する内向きのマーカー数</summary>
        private const int MarkerCount = 8;

        /// <summary>着弾範囲の境界色</summary>
        private static readonly Color32 DangerColor = new(238, 15, 49, 0);
        /// <summary>カウントダウンの表示色</summary>
        private static readonly Color32 CountdownColor = new(255, 98, 22, 0);
        /// <summary>発射元を示す補助線の色</summary>
        private static readonly Color32 SourceColor = new(125, 20, 41, 0);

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
        /// 描画用メッシュとマテリアルを解放する
        /// </summary>
        private void OnDestroy() {
            _mesh?.Dispose();
            Destroy(_material);
        }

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
                var borderWidth = Mathf.Min(0.09f, _radius * 0.06f);
                var timerRadius = (_radius - borderWidth) * Mathf.Clamp01(_remaining);
                _mesh.Ring(Vector3.zero, _radius - borderWidth, borderWidth, DangerColor, 64);
                if (timerRadius > 0.0f) {
                    var timerWidth = Mathf.Min(borderWidth * 0.55f, timerRadius);
                    _mesh.Ring(Vector3.zero, timerRadius - timerWidth, timerWidth, CountdownColor, 64);
                }

                DrawBoundaryMarkers(borderWidth);
                _mesh.Beam(_sourceOffset, Vector3.zero, borderWidth * 0.22f, SourceColor);
            }

            _mesh.Submit();
            _dirty = false;
        }

        /// <summary>
        /// 着弾範囲の境界に内向きのマーカーを並べる
        /// </summary>
        /// <param name="borderWidth">予告円の線幅</param>
        private void DrawBoundaryMarkers(float borderWidth) {
            var markerLength = Mathf.Min(_radius * 0.16f, 0.48f);
            var markerRadius = _radius - borderWidth;
            for (var index = 0; index < MarkerCount; index++) {
                var angle = index * (2.0f * Mathf.PI / MarkerCount);
                var outward = new Vector3(Mathf.Cos(angle), 0.0f, Mathf.Sin(angle));
                var tangent = new Vector3(-outward.z, 0.0f, outward.x);
                var edge = outward * markerRadius;
                var wing = tangent * (markerLength * 0.55f);
                var tip = edge - outward * markerLength;
                _mesh.Beam(edge + wing, tip, borderWidth * 0.45f, DangerColor);
                _mesh.Beam(edge - wing, tip, borderWidth * 0.45f, DangerColor);
            }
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
    }
}
