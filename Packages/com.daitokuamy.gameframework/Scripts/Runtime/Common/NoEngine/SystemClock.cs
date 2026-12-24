using System;

namespace GameFramework {
    /// <summary>端末の UTC 時刻を提供するシステム時計</summary>
    public sealed class SystemClock : ISystemClock {
        /// <inheritdoc/>
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
        /// <inheritdoc/>
        public long CurrentUnixTimeMilliseconds => UtcNow.ToUnixTimeMilliseconds();
    }
}
