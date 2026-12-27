using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Core;

namespace SampleGame.OutGame.Application {
    /// <summary>
    /// 出撃準備で参照するマスターの取得
    /// </summary>
    public interface IMasterRepository {
        /// <summary>ロード済みのミッションマスターをテーブル順に取得する</summary>
        IReadOnlyList<IBattleMissionMaster> BattleMissions { get; }

        /// <summary>
        /// 出撃準備セッションで必要なマスターテーブルをロードする
        /// </summary>
        /// <param name="cancellationToken">読み込みを中止するトークン</param>
        UniTask LoadAsync(CancellationToken cancellationToken);

        /// <summary>
        /// 標準装備のマスターを取得する
        /// </summary>
        /// <param name="role">対象の兵科</param>
        IBattleLoadoutMaster FindBattleLoadout(SortieRole role);

        /// <summary>
        /// 武器のマスターを取得する
        /// </summary>
        /// <param name="id">武器マスターの ID</param>
        IBattleWeaponMaster FindBattleWeapon(string id);
    }
}
