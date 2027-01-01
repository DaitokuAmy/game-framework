using ActionSequencer;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// モーションに合わせて指定した SE の再生を要求する
    /// </summary>
    public sealed class SESignalEvent : SignalSequenceEvent {
        [SerializeField, Tooltip("再生する SE")]
        private SECueReference _cue;

        /// <summary>再生するキュー</summary>
        public SECueReference Cue => _cue;
        /// <inheritdoc/>
        public override string TimelineText => _cue.IsAssigned ? $"{_cue.SheetName}/{_cue.CueId}" : "SE 未設定";
    }
}
