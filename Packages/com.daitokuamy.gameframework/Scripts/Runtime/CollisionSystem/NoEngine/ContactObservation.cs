namespace GameFramework.CollisionSystem {
    /// <summary>
    /// 一回の観測の検出有無と詳細
    /// </summary>
    /// <typeparam name="TDetails">検出時の詳細の型</typeparam>
    public readonly struct ContactObservation<TDetails> {
        private readonly TDetails _details;

        /// <summary>何も検出しなかった観測</summary>
        public static ContactObservation<TDetails> NoDetection => default;
        /// <summary>検出したか</summary>
        public bool HasDetection { get; }

        /// <summary>
        /// 検出した観測を生成する
        /// </summary>
        /// <param name="details">検出時の詳細</param>
        private ContactObservation(TDetails details) {
            _details = details;
            HasDetection = true;
        }

        /// <summary>
        /// 検出した観測を返す
        /// </summary>
        /// <param name="details">検出時の詳細</param>
        public static ContactObservation<TDetails> Detected(TDetails details) {
            return new ContactObservation<TDetails>(details);
        }

        /// <summary>
        /// 検出した場合に詳細を取得する
        /// </summary>
        /// <param name="details">検出時の詳細。未検出の場合は既定値</param>
        /// <returns>検出した場合はtrue</returns>
        public bool TryGetDetails(out TDetails details) {
            details = _details;
            return HasDetection;
        }
    }
}
