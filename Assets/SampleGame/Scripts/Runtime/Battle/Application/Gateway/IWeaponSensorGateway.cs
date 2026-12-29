using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 敵機の受け判定と発射した弾の衝突を監視する
    /// </summary>
    public interface IWeaponSensorGateway {
        /// <summary>
        /// 出現した機体の判定を登録する
        /// </summary>
        /// <param name="enemyId">個体 ID</param>
        /// <param name="body">判定が設定されたルート</param>
        void RegisterEnemy(int enemyId, Transform body);

        /// <summary>
        /// 機体の返却前に判定を解除する
        /// </summary>
        /// <param name="enemyId">個体 ID</param>
        void UnregisterEnemy(int enemyId);

        /// <summary>
        /// 銃口と照準から発射方向と遮蔽物までの距離を求める
        /// </summary>
        /// <param name="muzzle">銃口位置</param>
        /// <param name="aim">カメラの照準</param>
        /// <param name="owner">発射元</param>
        (Ray Ray, float Distance, RaycastHit? Obstacle) GetShotPath(Vector3 muzzle, Ray aim, Transform owner);

        /// <summary>
        /// 遮蔽物までの区間で最初に接触する敵と接触距離を求める
        /// </summary>
        /// <param name="path">銃口からの射線</param>
        /// <param name="range">射程と遮蔽物で制限した距離</param>
        (int? TargetId, float Distance) FindBeamTarget(Ray path, float range);

        /// <summary>
        /// 再生中の弾を接触判定に登録する
        /// </summary>
        /// <param name="handle">追跡する弾</param>
        /// <param name="blastRadius">着弾時の爆発半径</param>
        /// <param name="obstacle">射程内で射線を遮る面。遮蔽物がなければ null</param>
        void RegisterProjectile(IProjectileHandle handle, float blastRadius, RaycastHit? obstacle);

        /// <summary>
        /// パルスの範囲に入った敵を検出する
        /// </summary>
        /// <param name="center">発動位置</param>
        /// <param name="radius">有効半径</param>
        void Pulse(Vector3 center, float radius);

        /// <summary>
        /// 敵機の受け判定をすべて解除する
        /// </summary>
        void ClearEnemies();

        /// <summary>
        /// 武器の攻撃判定をすべて解除する
        /// </summary>
        void ClearAttacks();
    }
}
