using ActionSequencer;
using GameFramework.ActorSystem;
using GameFramework.VfxSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// Body経由でのエフェクト再生用のイベント
    /// </summary>
    public sealed class BodyEffectSignalEvent : SignalSequenceEvent {
        [Tooltip("エフェクトの再生情報")]
        public VfxContext context;

        [Header("ロケーター情報")]
        [Tooltip("座標基準となるLocator名")]
        public string positionLocator;
        [Tooltip("回転基準となるLocator名")]
        public string rotationLocator;
    }

    /// <summary>
    /// Body経由でのエフェクト再生用のイベントのハンドラ
    /// </summary>
    public sealed class BodyEffectSignalEventHandler : SignalSequenceEventHandler<BodyEffectSignalEvent> {
        private VfxManager _vfxManager;
        private ActorBody _owner;

        /// <summary>
        /// 初期化処理
        /// </summary>
        public void Setup(VfxManager vfxManager, ActorBody owner) {
            _vfxManager = vfxManager;
            _owner = owner;
        }

        /// <summary>
        /// 通知時処理
        /// </summary>
        protected override void OnInvoke(BodyEffectSignalEvent sequenceEvent) {
            var positionRoot = _owner?.Locators[sequenceEvent.positionLocator];
            var rotationRoot = _owner?.Locators[sequenceEvent.rotationLocator];
            var context = sequenceEvent.context;
            if (_owner != null) {
                context.localScale *= _owner.BaseScale;
            }

            _vfxManager.Play(context, positionRoot, rotationRoot, _owner?.LayeredTime, null, _owner?.GameObject.layer ?? -1);
        }
    }
}