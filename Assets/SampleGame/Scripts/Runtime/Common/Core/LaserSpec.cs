using System;

namespace SampleGame.Core {
    /// <summary>
    /// 強化補正適用後のレーザー性能
    /// </summary>
    public readonly struct LaserSpec {
        /// <summary>満タン時のエネルギー</summary>
        public decimal Capacity { get; }
        /// <summary>銃口からの最大射程（m）</summary>
        public float Range { get; }
        /// <summary>毎秒消費するエネルギー</summary>
        public decimal Consumption { get; }
        /// <summary>連続命中時の秒間ダメージ</summary>
        public decimal DamagePerSecond { get; }
        /// <summary>命中間隔のティック数</summary>
        public long IntervalTicks { get; }
        /// <summary>満タンから照射できるティック数</summary>
        public long DurationTicks { get; }

        /// <summary>
        /// 一回以上の有効な命中が成立する性能を設定する
        /// </summary>
        /// <param name="capacity">エネルギー容量</param>
        /// <param name="consumption">毎秒消費量</param>
        /// <param name="damagePerSecond">秒間ダメージ</param>
        /// <param name="interval">命中間隔（秒）</param>
        /// <param name="range">銃口からの最大射程（m）</param>
        public LaserSpec(decimal capacity, decimal consumption, decimal damagePerSecond, decimal interval, float range = 80) {
            if (capacity <= 0 || consumption <= 0 || damagePerSecond <= 0 || interval <= 0 || !(range > 0) || float.IsInfinity(range)) {
                throw new ArgumentException("レーザー性能には正の値が必要です。");
            }

            Capacity = capacity;
            Range = range;
            Consumption = consumption;
            DamagePerSecond = damagePerSecond;
            IntervalTicks = (long)decimal.Round(interval * TimeSpan.TicksPerSecond);
            DurationTicks = (long)(capacity / consumption * TimeSpan.TicksPerSecond);
            var damage = damagePerSecond * IntervalTicks / TimeSpan.TicksPerSecond;
            if (IntervalTicks > DurationTicks || damage < 1 || damage > int.MaxValue) {
                throw new ArgumentException("照射時間内に有効な命中が成立しません。");
            }
        }
    }
}
