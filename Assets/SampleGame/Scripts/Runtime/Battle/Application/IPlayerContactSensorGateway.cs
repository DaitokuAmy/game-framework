using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 操作対象プレイヤーの接触観測を制御する
    /// </summary>
    public interface IPlayerContactSensorGateway {
        /// <summary>
        /// プレイヤー Body の接地観測を開始する
        /// </summary>
        /// <param name="body">接地を観測するプレイヤーの Body</param>
        void Enable(Transform body);

        /// <summary>
        /// 接地観測を終了する
        /// </summary>
        void Disable();
    }
}
