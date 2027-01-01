using System;

namespace GameFramework.CollisionSystem {
    /// <summary>
    /// 接触の観測結果と検出有無の変化を保持する
    /// </summary>
    /// <typeparam name="TDetails">検出時の詳細の型</typeparam>
    public sealed class ContactSensor<TDetails> {
        private readonly IContactSensorQuery<TDetails> _query;

        /// <summary>前回の観測。前回の観測がなければnull</summary>
        public ContactObservation<TDetails>? Previous { get; private set; }
        /// <summary>今回の観測。初回の観測前はnull</summary>
        public ContactObservation<TDetails>? Current { get; private set; }
        /// <summary>前回の未検出から今回の検出への変化があったか</summary>
        public bool DidStartDetecting => Previous?.HasDetection == false && Current?.HasDetection == true;
        /// <summary>前回の検出から今回の未検出への変化があったか</summary>
        public bool DidStopDetecting => Previous?.HasDetection == true && Current?.HasDetection == false;

        /// <summary>
        /// 観測に使うQueryを設定する
        /// </summary>
        /// <param name="query">構成済みの接触観測Query</param>
        public ContactSensor(IContactSensorQuery<TDetails> query) {
            _query = query ?? throw new ArgumentNullException(nameof(query));
        }

        /// <summary>
        /// 接触を観測し、現在と前回の結果を更新する
        /// </summary>
        public void Tick() {
            var observation = _query.Observe();
            Previous = Current;
            Current = observation;
        }
    }
}
