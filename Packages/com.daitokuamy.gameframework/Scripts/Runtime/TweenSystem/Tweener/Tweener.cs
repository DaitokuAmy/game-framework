using UnityEngine;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// 1つの補間を行うTweenerの基底
    /// </summary>
    public abstract class Tweener : Tween {
        /// <inheritdoc/>
        public sealed override float Duration => GetDurationWithLoops(Length);

        /// <inheritdoc/>
        protected sealed override float CycleDuration => Length;

        /// <summary>経過時間</summary>
        protected float Elapsed { get; private set; }

        /// <summary>補間時間</summary>
        protected float Length { get; private set; }

        private TweenCurve _curve;

        /// <summary>設定中のイージング</summary>
        public EaseType Ease { get; private set; } = EaseType.Linear;

        /// <inheritdoc/>
        protected sealed override void OnTick(float deltaTime) {
            var remaining = deltaTime;

            while (remaining > 0.0f) {
                remaining = ConsumeLoopInterval(remaining);
                if (remaining <= 0.0f) {
                    return;
                }

                if (!IsCurrentCycleReversed) {
                    var cycleRemaining = Mathf.Max(0.0f, Length - Elapsed);

                    if (remaining < cycleRemaining) {
                        Elapsed += remaining;
                        Apply(EvaluateEased(Mathf.Clamp01(Elapsed / Length)));
                        return;
                    }

                    Elapsed = Length;
                    Apply(EvaluateEased(1.0f));
                    remaining -= cycleRemaining;
                }
                else {
                    var cycleRemaining = Mathf.Max(0.0f, Elapsed);

                    if (remaining < cycleRemaining) {
                        Elapsed -= remaining;
                        Apply(EvaluateEased(Mathf.Clamp01(Elapsed / Length)));
                        return;
                    }

                    Elapsed = 0.0f;
                    Apply(EvaluateEased(0.0f));
                    remaining -= cycleRemaining;
                }

                if (CompleteCycleInternal()) {
                    return;
                }
            }
        }

        /// <inheritdoc/>
        protected sealed override void OnForceComplete() {
            var endpoint = IsFinalCycleReversed ? 0.0f : 1.0f;
            Apply(_curve?.Evaluate(0.0f, 1.0f, endpoint) ?? endpoint);
        }

        /// <inheritdoc/>
        protected sealed override void OnPrepareForLoopRestart() {
            Elapsed = IsCurrentCycleReversed ? Length : 0.0f;
        }

        /// <inheritdoc/>
        protected sealed override void OnApplyLoopStartState() {
            Apply(EvaluateEased(IsCurrentCycleReversed ? 1.0f : 0.0f));
        }

        /// <summary>
        /// 補間値を適用（eased: 0..1）
        /// </summary>
        /// <param name="eased">イージング適用後の補間割合</param>
        protected abstract void Apply(float eased);

        /// <inheritdoc/>
        protected override void OnReset() {
            Elapsed = 0.0f;
            Length = 0.0f;
            Ease = EaseType.Linear;
            _curve = null;
            OnResetTweener();
        }

        /// <summary>
        /// Tweener固有のReset処理
        /// </summary>
        protected virtual void OnResetTweener() { }

        /// <summary>
        /// Easeを設定
        /// </summary>
        /// <param name="ease">適用するイージングの種類</param>
        public Tweener SetEase(EaseType ease) {
            Ease = ease;
            _curve = null;
            return this;
        }

        /// <summary>
        /// 補間カーブを設定
        /// </summary>
        /// <param name="curve">適用する補間曲線</param>
        public Tweener SetCurve(AnimationCurve curve) {
            _curve = curve == null ? null : new TweenCurve(curve);
            return this;
        }

        /// <summary>
        /// イージングまたは補間カーブの設定を適用
        /// </summary>
        /// <param name="curve">適用する補間曲線</param>
        public Tweener SetTweenCurve(TweenCurve curve) {
            _curve = curve;
            return this;
        }

        /// <summary>
        /// 補間率を評価
        /// </summary>
        /// <param name="t01">イージング適用前の補間割合</param>
        protected float EvaluateEased(float t01) {
            return _curve?.Evaluate(0.0f, 1.0f, t01) ?? Ease.Evaluate(t01);
        }

        /// <summary>
        /// durationを設定（Poolから借りた直後に呼び出し）
        /// </summary>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        protected void SetupDuration(float duration) {
            Length = Mathf.Max(0.0001f, duration);
        }
    }
}
