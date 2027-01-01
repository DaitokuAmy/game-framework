using AudioConductor.Core;
using GameFramework.VfxSystem;
using SampleGame.Battle.Application;
using SampleGame.Presentation;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 戦場の爆発と戦闘曲を制御する
    /// </summary>
    public sealed class BattleEffectPresenter : IBattleEffectViewPort {
        /// <summary>床との深度競合を避けるパルス表示の高さ（m）</summary>
        private const float PulseGroundOffset = 0.05f;

        private readonly AudioManager _audioManager;
        private readonly VfxManager _vfxManager;

        private IBattleConfig _config;
        private PlaybackHandle _musicPlayback;
        private float _nextExplosionSoundTime;

        /// <summary>
        /// 戦場の効果と音響の出力先を受け取る
        /// </summary>
        /// <param name="audioManager">音響</param>
        /// <param name="vfxManager">バトルのエフェクト再生先</param>
        public BattleEffectPresenter(AudioManager audioManager, VfxManager vfxManager) {
            _audioManager = audioManager;
            _vfxManager = vfxManager;
        }

        /// <inheritdoc/>
        public void Prepare(IBattleConfig config) {
            _config = config;
        }

        /// <inheritdoc/>
        public void StartMusic() {
            if (!_musicPlayback.IsValid) {
                _musicPlayback = _audioManager.Play(_config.MusicCueSheetKey, _config.MusicCueSheetKey);
            }
        }

        /// <inheritdoc/>
        public void EndMusic(bool won) => _audioManager.Stop(_musicPlayback, won ? 3.2f : 1.2f);

        /// <inheritdoc/>
        public void Explode(Vector3 point) {
            _vfxManager.Play(new VfxContext { prefab = _config.ExplosionPrefab, relativePosition = point, localScale = Vector3.one });
            if (Time.time >= _nextExplosionSoundTime) {
                _nextExplosionSoundTime = Time.time + 0.12f;
                _audioManager.Play(_config.ExplosionCue.GetCueSheetName(), (int)_config.ExplosionCue);
            }
        }

        /// <inheritdoc/>
        public void Pulse(Vector3 point, float radius) {
            _vfxManager.Play(new VfxContext {
                prefab = _config.PulsePrefab,
                relativePosition = point + Vector3.up * PulseGroundOffset,
                localScale = Vector3.one * radius
            });
            _audioManager.Play(_config.PulseCue.GetCueSheetName(), (int)_config.PulseCue);
        }

        /// <inheritdoc/>
        public void Clear() => _vfxManager.Clear();
    }
}
