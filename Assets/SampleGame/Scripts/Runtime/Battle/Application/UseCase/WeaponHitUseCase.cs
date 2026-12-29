using SampleGame.Battle.DomainService;
using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 接触した機体と着弾地点を戦闘へ反映する
    /// </summary>
    public sealed class WeaponHitUseCase {
        private readonly BattleProgressDomainService _battleProgressDomainService;

        /// <summary>
        /// 防衛戦の操作先を受け取る
        /// </summary>
        /// <param name="battleProgressDomainService">防衛戦のドメインサービス</param>
        public WeaponHitUseCase(BattleProgressDomainService battleProgressDomainService) => _battleProgressDomainService = battleProgressDomainService;

        /// <summary>
        /// 受け判定を持つ個体への命中を通知する
        /// </summary>
        /// <param name="enemyId">個体 ID</param>
        /// <param name="pulse">パルスによる接触か</param>
        public void Hit(int enemyId, bool pulse) => _battleProgressDomainService.RecordHit(enemyId, pulse);

        /// <summary>
        /// 弾を止め、直撃ダメージまたは爆風判定を選択する
        /// </summary>
        /// <param name="handle">命中した弾</param>
        /// <param name="enemyId">命中した個体 ID</param>
        /// <param name="point">着弾地点</param>
        /// <param name="normal">接触面の外向き法線</param>
        /// <param name="blastRadius">発射した武器の爆発半径</param>
        /// <returns>追加で検出する爆風半径。直撃のみの場合はゼロ</returns>
        public float OnProjectileHit(IProjectileHandle handle, int enemyId, Vector3 point, Vector3 normal, float blastRadius) {
            handle.Hit(point, normal);
            if (blastRadius <= 0.0f) {
                Hit(enemyId, false);
                return 0.0f;
            }

            _battleProgressDomainService.RecordBlast(new System.Numerics.Vector3(point.x, point.y, point.z));
            return blastRadius;
        }
    }
}
