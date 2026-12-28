using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Core;
using SampleGame.Game.Core;

namespace SampleGame.Game.Application {
    /// <summary>
    /// プレイデータの永続化を担当する
    /// </summary>
    public interface ISignalBreakSaveRepository {
        /// <summary>
        /// 新規と読み取り不能を区別して保存データを取得する
        /// </summary>
        /// <param name="token">読込の取消</param>
        UniTask<SaveLoadResultDto> LoadAsync(CancellationToken token);

        /// <summary>
        /// 兵科と装備を一括で置換する
        /// </summary>
        /// <param name="data">確定候補</param>
        /// <param name="token">置換前までの取消</param>
        UniTask<SaveOutcome> SaveAsync(LoadoutSaveData data, CancellationToken token);
    }
}
