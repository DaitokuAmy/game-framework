using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 戦場での射線を観測する
    /// </summary>
    public interface IWeaponSensorGateway {
        /// <summary>
        /// 照準の起点から最初の遮蔽物までの距離を返す
        /// </summary>
        /// <param name="aim">照準のレイ</param>
        /// <param name="owner">除外する射手のルート</param>
        float MeasureRange(Ray aim, Transform owner);
    }
}
