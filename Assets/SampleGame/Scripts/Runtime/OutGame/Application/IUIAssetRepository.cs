using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.OutGame.Application {
    /// <summary>
    /// 出撃準備で表示する UI アセットの取得
    /// </summary>
    public interface IUIAssetRepository {
        /// <summary>
        /// ミッションのサムネイルを取得する
        /// </summary>
        /// <param name="request">取得するサムネイルの要求</param>
        /// <param name="cancellationToken">読み取りを中止するトークン</param>
        UniTask<Texture2D> LoadThumbnailAsync(MissionThumbnailAssetRequest request, CancellationToken cancellationToken);
    }
}
