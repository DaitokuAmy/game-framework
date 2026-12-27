using System.Threading;
using AudioConductor.Core.Models;
using Cysharp.Threading.Tasks;

namespace SampleGame.Application {
    /// <summary>
    /// 音声設定とキューシートの読み込み
    /// </summary>
    public interface IAudioAssetRepository {
        /// <summary>
        /// 共通の音声設定を読み込む
        /// </summary>
        /// <param name="cancellationToken">ロードのキャンセル</param>
        UniTask<AudioConductorSettings> LoadSettingsAsync(CancellationToken cancellationToken);

        /// <summary>
        /// キューシートを読み込む
        /// </summary>
        /// <param name="assetKey">キューシートのアセットキー</param>
        /// <param name="cancellationToken">ロードのキャンセル</param>
        UniTask<CueSheetAsset> LoadCueSheetAsync(string assetKey, CancellationToken cancellationToken);

        /// <summary>
        /// 読み込んだキューシートを解放する
        /// </summary>
        /// <param name="assetKey">ロード時のアセットキー</param>
        void UnloadCueSheet(string assetKey);
    }
}
