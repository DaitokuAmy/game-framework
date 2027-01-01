using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Core;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトル開始に必要なマスターの取得
    /// </summary>
    public interface IMasterRepository {
        /// <summary>
        /// バトルセッションで必要なマスターテーブルを読み込む
        /// </summary>
        /// <param name="cancellationToken">読み込みを中止するトークン</param>
        UniTask LoadAsync(CancellationToken cancellationToken);

        /// <summary>
        /// ミッション ID に対応するマスターを取得する
        /// </summary>
        /// <param name="missionId">確定したミッションの ID</param>
        IBattleMissionMaster FindBattleMission(string missionId);

        /// <summary>
        /// ステージ ID に対応するマスターを取得する
        /// </summary>
        /// <param name="battleStageId">ミッションが参照するステージ ID</param>
        IBattleStageMaster FindBattleStage(string battleStageId);

        /// <summary>
        /// プレイヤー ID に対応するマスターを取得する
        /// </summary>
        /// <param name="playerId">プレイヤーマスターの ID</param>
        IBattlePlayerMaster FindBattlePlayer(string playerId);

        /// <summary>
        /// 標準装備のマスターを取得する
        /// </summary>
        /// <param name="id">標準装備マスターの ID</param>
        IBattleLoadoutMaster FindBattleLoadout(string id);

        /// <summary>
        /// 武器のマスターを取得する
        /// </summary>
        /// <param name="id">武器マスターの ID</param>
        IBattleWeaponMaster FindBattleWeapon(string id);

        /// <summary>
        /// 武器 ID に対応する未強化の装備を取得する
        /// </summary>
        /// <param name="id">武器マスターの ID</param>
        EquipmentSnapshot FindBaseEquipment(string id);

        /// <summary>
        /// 敵機のマスターを取得する
        /// </summary>
        /// <param name="id">敵機マスターの ID</param>
        IBattleEnemyMaster FindBattleEnemy(string id);
    }
}
