using System.Threading;
using Cysharp.Threading.Tasks;

namespace SampleGame.Application {
    /// <summary>
    /// 使用するキューシートの登録と解除
    /// </summary>
    public interface ICueSheetRegistry {
        /// <summary>
        /// キューシートを読み込んで登録する
        /// </summary>
        /// <param name="assetKey">キューシートのアセットキー</param>
        /// <param name="cancellationToken">登録のキャンセル</param>
        UniTask RegisterAsync(string assetKey, CancellationToken cancellationToken);

        /// <summary>
        /// キューシートの使用を終了する
        /// </summary>
        /// <param name="assetKey">登録時のアセットキー</param>
        void Unregister(string assetKey);
    }
}
