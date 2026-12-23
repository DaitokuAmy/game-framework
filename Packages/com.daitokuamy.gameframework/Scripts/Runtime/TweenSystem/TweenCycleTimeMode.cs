namespace GameFramework.TweenSystem {
    /// <summary>
    /// Tweenのサイクル時間を進める方式
    /// </summary>
    public enum TweenCycleTimeMode {
        /// <summary>コンポーネントごとに独立して進行</summary>
        Independent,

        /// <summary>Time.timeAsDoubleを基準に同期</summary>
        ScaledTime,

        /// <summary>Time.unscaledTimeAsDoubleを基準に同期</summary>
        UnscaledTime,
    }
}
