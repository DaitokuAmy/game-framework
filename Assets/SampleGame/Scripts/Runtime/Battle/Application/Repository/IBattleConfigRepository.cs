using System.Threading;
using Cysharp.Threading.Tasks;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトル共通設定の取得
    /// </summary>
    public interface IBattleConfigRepository {
        /// <summary>読み込み済みのバトル設定</summary>
        IBattleConfig Config { get; }

        /// <summary>
        /// 現在のバトルで使用する設定を読み込む
        /// </summary>
        /// <param name="cancellationToken">ロードのキャンセル</param>
        UniTask LoadAsync(CancellationToken cancellationToken);
    }
}
