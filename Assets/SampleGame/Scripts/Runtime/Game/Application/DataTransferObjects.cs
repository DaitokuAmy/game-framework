using SampleGame.Core;
using SampleGame.Game.Core;

namespace SampleGame.Game.Application {
    /// <summary>
    /// セーブの読み込み結果と復元する兵装
    /// </summary>
    public readonly struct SaveLoadResultDto {
        /// <summary>ファイルの読み込み結果</summary>
        public LoadStatus Status { get; }
        /// <summary>確定済みの兵装</summary>
        public LoadoutSaveData Data { get; }

        /// <summary>
        /// 読み込み結果を作る
        /// </summary>
        /// <param name="status">ファイルの読み込み結果</param>
        /// <param name="data">復元する兵装</param>
        public SaveLoadResultDto(LoadStatus status, LoadoutSaveData data = null) {
            Status = status;
            Data = data;
        }
    }
}
