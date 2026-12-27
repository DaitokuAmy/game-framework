using System;
using System.Globalization;
using System.Threading;
using AudioConductor.Core.Models;
using Cysharp.Threading.Tasks;
using GameFramework.AssetSystem;
using SampleGame.Application;
using UnityEngine;

namespace SampleGame.Infrastructure {
    /// <summary>
    /// セッションが使用する音声設定とキューシートを管理
    /// </summary>
    public sealed class AudioAssetRepository : IAudioAssetRepository, IDisposable {
        private const string SettingsAddress = "Assets/SampleGameAssets/Audio/dat_aud_conductor_settings.asset";

        private readonly SimpleAssetStorage _assetStorage = new(AssetUtility.CreateAssetLoaders());

        /// <inheritdoc/>
        UniTask<AudioConductorSettings> IAudioAssetRepository.LoadSettingsAsync(CancellationToken cancellationToken) =>
            LoadAsync<AudioConductorSettings>(SettingsAddress, cancellationToken);

        /// <inheritdoc/>
        UniTask<CueSheetAsset> IAudioAssetRepository.LoadCueSheetAsync(string assetKey, CancellationToken cancellationToken) =>
            LoadAsync<CueSheetAsset>(ResolveCueSheetAddress(assetKey), cancellationToken);

        /// <inheritdoc/>
        void IAudioAssetRepository.UnloadCueSheet(string assetKey) => _assetStorage.Unload<CueSheetAsset>(ResolveCueSheetAddress(assetKey));

        /// <inheritdoc/>
        void IDisposable.Dispose() => _assetStorage.Dispose();

        /// <summary>
        /// キューシートのアドレスを解決する
        /// </summary>
        /// <param name="assetKey">キューシートのアセットキー</param>
        private static string ResolveCueSheetAddress(string assetKey) {
            const string audioRoot = "Assets/SampleGameAssets/Audio";
            if (assetKey != null && assetKey.StartsWith("bgm_", StringComparison.Ordinal)) {
                return $"{audioRoot}/Bgm/dat_aud_{assetKey}.asset";
            }
            if (assetKey != null && assetKey.Length > 3 && assetKey.StartsWith("se_", StringComparison.Ordinal)) {
                var category = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(assetKey[3..].Replace('_', ' ')).Replace(" ", "");
                return $"{audioRoot}/SE/{category}/dat_aud_{assetKey}.asset";
            }

            throw new ArgumentException($"キューシートのアセットキーが不正です: {assetKey}", nameof(assetKey));
        }

        /// <summary>
        /// 指定アドレスの音声アセットを読み込む
        /// </summary>
        /// <param name="address">アセットのアドレス</param>
        /// <param name="cancellationToken">ロードのキャンセル</param>
        private async UniTask<TAsset> LoadAsync<TAsset>(string address, CancellationToken cancellationToken) where TAsset : ScriptableObject {
            var asset = await _assetStorage.LoadAsync<TAsset>(address, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            return asset != null ? asset : throw new InvalidOperationException($"音声アセットを読み込めませんでした: {address}");
        }
    }
}
