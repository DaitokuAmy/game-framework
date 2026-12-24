using System;

namespace GameFramework {
    /// <summary>現在時刻を提供するシステム時計</summary>
    public interface ISystemClock {
        /// <summary>現在の UTC 時刻</summary>
        DateTimeOffset UtcNow { get; }
        /// <summary>現在の Unix 時刻（ミリ秒）</summary>
        long CurrentUnixTimeMilliseconds { get; }
    }
}
