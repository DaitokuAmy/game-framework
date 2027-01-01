using UnityEngine;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// Transformのpositionをtoへ補間するTweener
    /// </summary>
    public sealed class MoveToTweener : Tweener {
        private Transform _target = null!;
        private Vector3 _from;
        private Vector3 _to;
        private Space _space;

        /// <summary>
        /// 初期化（fromはBegin時にキャプチャ）
        /// </summary>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了位置</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        /// <param name="space">補間に使う座標空間</param>
        public MoveToTweener Setup(Transform target, Vector3 to, float duration, Space space = Space.World) {
            _target = target;
            _to = to;
            _space = space;
            SetupDuration(duration);
            return this;
        }

        /// <inheritdoc/>
        protected override void OnBegin() {
            if (_target == null) {
                _from = default;
                return;
            }

            _from = _space == Space.World ? _target.position : _target.localPosition;
        }

        /// <inheritdoc/>
        protected override void Apply(float eased) {
            if (_target == null) {
                return;
            }

            var value = Vector3.LerpUnclamped(_from, _to, eased);
            if (_space == Space.World) {
                _target.position = value;
                return;
            }

            _target.localPosition = value;
        }

        /// <inheritdoc/>
        protected override void OnResetTweener() {
            _target = null!;
            _from = default;
            _to = default;
            _space = Space.World;
        }
    }
}
