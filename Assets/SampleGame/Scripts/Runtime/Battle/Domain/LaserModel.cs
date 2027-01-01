using System;
using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// レーザーの残量と同一個体への連続命中を管理する
    /// </summary>
    public sealed class LaserModel : WeaponModel {
        private readonly LaserSpec _spec;
        private int? _targetId;
        private long _contactTicks;
        private decimal _fraction;
        private double _tickRemainder;
        private bool _beaming;
        private bool _requiresRelease;

        /// <summary>レーザーの武器定義</summary>
        public new IBattleLaserMaster Master => (IBattleLaserMaster)base.Master;
        private long RemainingTicks { get; set; }
        /// <inheritdoc/>
        public override float EnergyRatio => (float)RemainingTicks / _spec.DurationTicks;
        /// <inheritdoc/>
        public override bool Beaming => _beaming;
        /// <inheritdoc/>
        public override bool RequiresRelease => _requiresRelease;

        /// <summary>
        /// 満タンで照射を準備する
        /// </summary>
        /// <param name="spec">照射性能</param>
        /// <param name="master">レーザーの武器定義</param>
        public LaserModel(IBattleLaserMaster master, LaserSpec spec) : base(master) {
            if (spec.IntervalTicks <= 0 || spec.DurationTicks < spec.IntervalTicks) {
                throw new ArgumentException("命中間隔または照射時間が不正です。", nameof(spec));
            }
            _spec = spec;
            Refill(false);
        }

        /// <inheritdoc/>
        public override void Refill() {
            Refill(RequiresRelease);
            Reload = 0;
        }

        /// <inheritdoc/>
        protected override void TickWeapon(float seconds, WeaponInput input, bool held, int? targetId, Action<int, int> applyDamage) {
            if (!held) {
                Release();
            }

            if (Reload > 0) {
                Reload = Math.Max(0, Reload - seconds);
                if (Reload == 0) {
                    Refill(held);
                }
                return;
            }

            if (input.Reload && EnergyRatio < 1) {
                StopFiring();
                Reload = Master.ReloadDuration;
                return;
            }

            if (!input.Shoot || RequiresRelease) {
                StopFiring();
                return;
            }

            var remaining = Advance(seconds, targetId, applyDamage);
            if (RemainingTicks == 0) {
                Reload = Math.Max(0, Master.ReloadDuration - (float)remaining);
                if (Reload == 0) {
                    Refill(held);
                }
            }
        }

        /// <summary>
        /// 装填完了時に発射入力を保持していた場合は解除を待つ
        /// </summary>
        /// <param name="held">発射を保持しているか</param>
        private void Refill(bool held) {
            StopFiring();
            _requiresRelease = held;
            RemainingTicks = _spec.DurationTicks;
            _tickRemainder = 0;
        }

        /// <summary>
        /// 発射入力の解除を反映する
        /// </summary>
        private void Release() {
            StopFiring();
            _requiresRelease = false;
        }

        /// <summary>
        /// 残量が尽きるまでの連続命中を処理し、装填に回せる秒数を返す
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <param name="targetId">最初に接触した敵の個体 ID</param>
        /// <param name="applyDamage">個体 ID と命中ごとの威力を受け取る処理</param>
        private double Advance(double seconds, int? targetId, Action<int, int> applyDamage) {
            var elapsed = seconds * TimeSpan.TicksPerSecond + _tickRemainder;
            var ticks = (long)Math.Round(elapsed);
            _tickRemainder = elapsed - ticks;
            var used = Math.Min(RemainingTicks, ticks);
            RemainingTicks -= used;
            if (_targetId != targetId) {
                StopFiring();
                _targetId = targetId;
            }

            _beaming = true;
            if (targetId.HasValue) {
                _contactTicks += used;
                while (_contactTicks >= _spec.IntervalTicks) {
                    _contactTicks -= _spec.IntervalTicks;
                    _fraction += _spec.DamagePerSecond * _spec.IntervalTicks / TimeSpan.TicksPerSecond;
                    var damage = (int)_fraction;
                    _fraction -= damage;
                    applyDamage(targetId.Value, damage);
                }
            }

            if (RemainingTicks == 0) {
                StopFiring();
            }

            return (double)(ticks - used) / TimeSpan.TicksPerSecond;
        }

        /// <summary>
        /// 照射を止め、途中の命中時間とダメージの端数を破棄する
        /// </summary>
        protected override void StopFiring() {
            _beaming = false;
            _targetId = null;
            _contactTicks = 0;
            _fraction = 0;
        }
    }
}
