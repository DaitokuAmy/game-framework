namespace GameFramework.CollisionSystem {
    /// <summary>
    /// 一回分の接触観測を行う
    /// </summary>
    /// <typeparam name="TDetails">検出時の詳細の型</typeparam>
    public interface IContactSensorQuery<TDetails> {
        /// <summary>
        /// 現在の接触を観測する
        /// </summary>
        ContactObservation<TDetails> Observe();
    }
}
