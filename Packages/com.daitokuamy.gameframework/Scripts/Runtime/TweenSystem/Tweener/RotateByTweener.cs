using UnityEngine;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// Transformのrotationを指定軸まわりに相対回転するTweener
    /// </summary>
    public sealed class RotateByTweener : Tweener {
        private Transform _target = null!;
        private Vector3 _axis;
        private float _angle;
        private Quaternion _from;
        private Space _space;

        /// <summary>
        /// 初期化（fromはBegin時にキャプチャ）
        /// </summary>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="axis">回転軸</param>
        /// <param name="angle">回転量（度）</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        /// <param name="space">補間に使う座標空間</param>
        public RotateByTweener Setup(Transform target, Vector3 axis, float angle, float duration, Space space = Space.Self) {
            _target = target;
            _axis = axis.normalized;
            _angle = angle;
            _space = space;
            SetupDuration(duration);
            return this;
        }

        /// <inheritdoc/>
        protected override void OnBegin() {
            if (_target == null) {
                _from = Quaternion.identity;
                return;
            }

            _from = _space == Space.World ? _target.rotation : _target.localRotation;
        }

        /// <inheritdoc/>
        protected override void Apply(float eased) {
            if (_target == null) {
                return;
            }

            var delta = Quaternion.AngleAxis(_angle * eased, _axis);
            if (_space == Space.World) {
                _target.rotation = delta * _from;
                return;
            }

            _target.localRotation = _from * delta;
        }

        /// <inheritdoc/>
        protected override void OnResetTweener() {
            _target = null!;
            _axis = default;
            _angle = 0.0f;
            _from = Quaternion.identity;
            _space = Space.Self;
        }
    }
}
