using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 武器 Actor の装着、照準と発射演出を操作する
    /// </summary>
    public interface IWeaponActorViewPort {
        /// <summary>弾の生成元</summary>
        GameObject BulletPrefab { get; }
        /// <summary>発射演出を再生せずに参照する銃口位置</summary>
        Vector3 Muzzle { get; }

        /// <summary>
        /// 武器の装備者を設定する
        /// </summary>
        /// <param name="owner">装備者のルート</param>
        void Equip(Transform owner);

        /// <summary>
        /// 銃の向きと残り装填時間を反映する
        /// </summary>
        /// <param name="direction">照準方向</param>
        /// <param name="reloadRatio">残り装填時間の割合</param>
        void SetAim(Vector3 direction, float reloadRatio);

        /// <summary>
        /// 発射演出を開始し、弾の出発点となる銃口の位置を返す
        /// </summary>
        Vector3 Fire();

        /// <summary>
        /// 照射状態を反映し、照射の立ち上がりで演出を再生する
        /// </summary>
        /// <param name="active">照射中か</param>
        void SetBeamActive(bool active);
    }
}
