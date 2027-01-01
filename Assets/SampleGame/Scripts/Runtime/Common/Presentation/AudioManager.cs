using System;
using System.Collections.Generic;
using System.Threading;
using AudioConductor.Core;
using Cysharp.Threading.Tasks;
using R3;
using SampleGame.Application;
using SampleGameEngine;

namespace SampleGame.Presentation {
    /// <summary>
    /// MainSession で共有する音声再生を管理
    /// </summary>
    public sealed class AudioManager : ICueSheetRegistry, ISoundPlayback, IDisposable {
        private readonly IAudioAssetRepository _audioAssetRepository;
        private readonly SemaphoreSlim _registrationLock = new(1);
        private readonly Dictionary<string, (string SheetName, int ReferenceCount)> _registrations = new();
        private readonly Dictionary<string, (CueSheetHandle Handle, List<PlaybackHandle> Playbacks)> _cueSheets = new();

        private Conductor _conductor;

        /// <summary>
        /// 音声マネージャーを構築
        /// </summary>
        /// <param name="audioAssetRepository">共通音声設定の取得先</param>
        public AudioManager(IAudioAssetRepository audioAssetRepository) => _audioAssetRepository = audioAssetRepository;

        /// <summary>
        /// 共通設定を読み込み再生基盤を初期化
        /// </summary>
        /// <param name="cancellationToken">ロードのキャンセル</param>
        public async UniTask InitializeAsync(CancellationToken cancellationToken) {
            var settings = await _audioAssetRepository.LoadSettingsAsync(cancellationToken);
            _conductor = new Conductor(settings);
        }

        /// <inheritdoc/>
        public void PlayOneShot(string sheetName, string cueName) => Play(sheetName, cueName);

        /// <summary>
        /// 登録済みのキューを再生
        /// </summary>
        /// <param name="sheetName">キューシート名</param>
        /// <param name="cueName">キュー名</param>
        public PlaybackHandle Play(string sheetName, string cueName) => string.IsNullOrEmpty(cueName) ? default : PlayInternal(sheetName, cueName, 0);

        /// <summary>
        /// 登録済みのキューを ID で再生
        /// </summary>
        /// <param name="sheetName">キューシート名</param>
        /// <param name="cueId">キュー ID</param>
        public PlaybackHandle Play(string sheetName, int cueId) => PlayInternal(sheetName, null, cueId);

        /// <summary>
        /// 指定の再生を停止
        /// </summary>
        /// <param name="playback">停止する再生ハンドル</param>
        /// <param name="fadeTime">フェードする秒数</param>
        public void Stop(PlaybackHandle playback, float fadeTime) => _conductor.Stop(playback, fadeTime);

        /// <inheritdoc/>
        async UniTask ICueSheetRegistry.RegisterAsync(string assetKey, CancellationToken cancellationToken) {
            await _registrationLock.WaitAsync(cancellationToken);
            using var registration = Disposable.Create(() => _registrationLock.Release());
            cancellationToken.ThrowIfCancellationRequested();
            if (_registrations.TryGetValue(assetKey, out var existing)) {
                _registrations[assetKey] = (existing.SheetName, existing.ReferenceCount + 1);
                return;
            }

            var (canceled, asset) = await _audioAssetRepository.LoadCueSheetAsync(assetKey, cancellationToken).SuppressCancellationThrow();
            if (canceled || cancellationToken.IsCancellationRequested) {
                _audioAssetRepository.UnloadCueSheet(assetKey);
                throw new OperationCanceledException(cancellationToken);
            }

            var sheetName = asset.cueSheet.name;
            if (string.IsNullOrWhiteSpace(sheetName) || _cueSheets.ContainsKey(sheetName)) {
                _audioAssetRepository.UnloadCueSheet(assetKey);
                throw new InvalidOperationException($"キューシート名が空、または登録済みです: {sheetName}");
            }

            _cueSheets.Add(sheetName, (_conductor.RegisterCueSheet(asset), new List<PlaybackHandle>()));
            _registrations.Add(assetKey, (sheetName, 1));
        }

        /// <inheritdoc/>
        void ICueSheetRegistry.Unregister(string assetKey) {
            if (!_registrations.TryGetValue(assetKey, out var registration)) {
                return;
            }
            if (registration.ReferenceCount > 1) {
                _registrations[assetKey] = (registration.SheetName, registration.ReferenceCount - 1);
                return;
            }

            var sheet = _cueSheets[registration.SheetName];
            foreach (var playback in sheet.Playbacks) {
                _conductor.Stop(playback);
            }
            _conductor.UnregisterCueSheet(sheet.Handle);
            _cueSheets.Remove(registration.SheetName);
            _registrations.Remove(assetKey);
            _audioAssetRepository.UnloadCueSheet(assetKey);
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            _conductor?.Dispose();
            _conductor = null;
            _cueSheets.Clear();
            _registrations.Clear();
        }

        /// <summary>
        /// キューを再生してシート単位の再生一覧に追加する
        /// </summary>
        /// <param name="sheetName">キューシート名</param>
        /// <param name="cueName">名前で再生する場合のキュー名</param>
        /// <param name="cueId">ID で再生する場合のキュー ID</param>
        private PlaybackHandle PlayInternal(string sheetName, string cueName, int cueId) {
            if (string.IsNullOrEmpty(sheetName) || !_cueSheets.TryGetValue(sheetName, out var sheet)) {
                return default;
            }

            sheet.Playbacks.RemoveAll(playback => !_conductor.IsPlaying(playback));
            var handle = cueName == null ? _conductor.Play(sheet.Handle, cueId) : _conductor.Play(sheet.Handle, cueName);
            if (handle.IsValid) {
                sheet.Playbacks.Add(handle);
            }
            return handle;
        }
    }
}
