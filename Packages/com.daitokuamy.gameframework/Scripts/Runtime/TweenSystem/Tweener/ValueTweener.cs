using System;
using UnityEngine;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// 補間した値をコールバックに渡すTweener
    /// </summary>
    internal sealed class ValueTweener : Tweener {
        private float _from;
        private float _to;
        private Func<float> _getFrom;
        private Action<float> _onUpdate = null!;

        /// <summary>
        /// 開始値、終了値、反映処理を設定
        /// </summary>
        internal ValueTweener Setup(float from, float to, float duration, Action<float> onUpdate, Func<float> getFrom = null) {
            _from = from;
            _to = to;
            _getFrom = getFrom;
            _onUpdate = onUpdate;
            SetupDuration(duration);
            return this;
        }

        /// <inheritdoc/>
        protected override void OnBegin() {
            if (_getFrom != null) {
                _from = _getFrom();
            }
        }

        /// <inheritdoc/>
        protected override void Apply(float eased) {
            _onUpdate(Mathf.LerpUnclamped(_from, _to, eased));
        }

        /// <inheritdoc/>
        protected override void OnResetTweener() {
            _from = 0.0f;
            _to = 0.0f;
            _getFrom = null;
            _onUpdate = null!;
        }
    }
}
