using SampleGame.Battle.Application;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// バトルで共有する描画と音声の設定
    /// </summary>
    [CreateAssetMenu(fileName = "dat_gameplay_battle_config", menuName = "SampleGame/Config/Battle")]
    public sealed class BattleConfigData : ScriptableObject, IBattleConfig {
        [SerializeField]
        private GameObject _impactWarningPrefab;
        [SerializeField]
        private GameObject _explosionPrefab;
        [SerializeField]
        private GameObject _pulsePrefab;
        [SerializeField]
        private string _musicCueSheetKey;
        [SerializeField]
        private string[] _effectCueSheetKeys;
        [SerializeField]
        private SeBattle _explosionCue = SeBattle.Blast;
        [SerializeField]
        private SeBattle _pulseCue = SeBattle.Pulse;

        /// <inheritdoc/>
        GameObject IBattleConfig.ImpactWarningPrefab => _impactWarningPrefab;
        /// <inheritdoc/>
        GameObject IBattleConfig.ExplosionPrefab => _explosionPrefab;
        /// <inheritdoc/>
        GameObject IBattleConfig.PulsePrefab => _pulsePrefab;
        /// <inheritdoc/>
        string IBattleConfig.MusicCueSheetKey => _musicCueSheetKey;
        /// <inheritdoc/>
        string[] IBattleConfig.EffectCueSheetKeys => _effectCueSheetKeys;
        /// <inheritdoc/>
        SeBattle IBattleConfig.ExplosionCue => _explosionCue;
        /// <inheritdoc/>
        SeBattle IBattleConfig.PulseCue => _pulseCue;
    }
}
