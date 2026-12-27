using AudioConductor.Core;
using AudioConductor.Core.Models;
using UnityEngine;

namespace SampleGameEngine {
    public sealed partial class DefenseView {
        [SerializeField, Tooltip("防衛戦の BGM カテゴリと同時再生設定")]
        private AudioConductorSettings _musicSettings;
        [SerializeField, Tooltip("防衛戦の BGM キューシート")]
        private CueSheetAsset _musicCueSheet;

        private Conductor _conductor;
        private PlaybackHandle _music;
        private AudioSource _sound;
        private AudioClip _shot;
        private AudioClip _blast;
        private AudioClip _pulse;
        private AudioClip _magazine;
        private float _blastTime;

        /// <summary>
        /// 戦闘曲を再生し、射撃、装填、爆発、パルスの効果音を生成する
        /// </summary>
        private void InitializeSound() {
            _conductor = new Conductor(_musicSettings);
            var sheet = _conductor.RegisterCueSheet(_musicCueSheet);
            _music = _conductor.Play(sheet, "Relay");
            _sound = gameObject.AddComponent<AudioSource>();
            _sound.playOnAwake = false;
            _magazine = CreateSound("Magazine", 0.18f, 1750.0f, 0.72f);
            _shot = CreateSound("Sable", 0.13f, 780.0f, 0.53f);
            _blast = CreateSound("Detonation", 0.6f, 108.0f, 0.68f);
            _pulse = CreateSound("Discharge", 0.72f, 1120.0f, 0.1f);
        }

        /// <summary>
        /// 戦果演出とともに戦闘曲をフェードアウトする
        /// </summary>
        /// <param name="won">防衛に成功したか</param>
        private void EndMusic(bool won) => _conductor.Stop(_music, fadeTime: won ? 3.2f : 1.2f);

        /// <summary>
        /// 再生中の音とキューシートを含めて解放する
        /// </summary>
        private void ReleaseSound() {
            _conductor?.Dispose();
            _conductor = null;
            Destroy(_magazine);
            Destroy(_shot);
            Destroy(_blast);
            Destroy(_pulse);
        }

        /// <summary>
        /// 射撃音を再生する
        /// </summary>
        private void PlayShot() => _sound.PlayOneShot(_shot, 0.24f);

        /// <summary>
        /// 同時撃破による音量の上昇を抑えて爆発音を再生する
        /// </summary>
        private void PlayExplosion() {
            if (Time.time >= _blastTime) {
                _blastTime = Time.time + 0.12f;
                _sound.PlayOneShot(_blast, 0.48f);
            }
        }

        /// <summary>
        /// パルスの放電音を再生する
        /// </summary>
        private void PlayPulse() => _sound.PlayOneShot(_pulse, 0.36f);

        /// <summary>
        /// 周波数が減衰する波形にノイズを加える
        /// </summary>
        /// <param name="name">効果音名</param>
        /// <param name="seconds">再生時間</param>
        /// <param name="frequency">開始周波数</param>
        /// <param name="noise">ノイズの比率</param>
        private static AudioClip CreateSound(string name, float seconds, float frequency, float noise) {
            const int rate = 24000;
            var random = new System.Random(800);
            var buffer = new float[(int)(seconds * rate)];
            float phase = 0.0f;
            float rumble = 0.0f;
            for (int i = 0; i < buffer.Length; i++) {
                float t = (float)i / buffer.Length;
                phase += Mathf.PI * 2.0f * frequency * (0.14f + Mathf.Exp(-9.0f * t)) / rate;
                rumble = Mathf.Lerp(rumble, (float)random.NextDouble() * 2.0f - 1.0f, frequency < 200.0f ? 0.2f : 0.8f);
                buffer[i] = Mathf.Lerp(Mathf.Sin(phase), rumble, noise) * Mathf.Exp(-5.0f * t) * Mathf.Min(1.0f, t * 100.0f);
            }

            var clip = AudioClip.Create(name, buffer.Length, 1, rate, false);
            clip.SetData(buffer, 0);
            return clip;
        }
    }
}
