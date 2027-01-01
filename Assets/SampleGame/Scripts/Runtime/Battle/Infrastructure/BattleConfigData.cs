using SampleGame.Battle.Application;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// バトルで共有する演出の設定
    /// </summary>
    [CreateAssetMenu(fileName = "dat_gameplay_battle_config", menuName = "SampleGame/Config/Battle")]
    public sealed class BattleConfigData : ScriptableObject, IBattleConfig {
        [SerializeField, Min(0.0f), Tooltip("決着から戦果演出を始めるまでの待ち時間（秒）")]
        private float _resultDelaySeconds = 1.5f;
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
        float IBattleConfig.ResultDelaySeconds => Mathf.Max(0.0f, _resultDelaySeconds);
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
