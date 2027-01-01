using ActionSequencer;
using GameFramework.ActorSystem;
using GameFramework.PlayableSystem;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
        /// <summary>
        /// 指定されたクリップを一回再生する
        /// </summary>
        private abstract class ClipState : IActionState<BattleCharacterActorData.ClipActionInfo> {
            private readonly BattleCharacterActorView _view;
            private SequenceHandle _sequenceHandle;

            private AnimationClipPlayable _playable;
            private float _duration;
            private float _outBlend;

            /// <summary>
            /// クリップ再生の対象を設定する
            /// </summary>
            /// <param name="view">表示を制御するView</param>
            protected ClipState(BattleCharacterActorView view) {
                _view = view;
            }

            /// <inheritdoc/>
            public virtual void Enter(BattleCharacterActorData.ClipActionInfo args) {
                _duration = args.Clip.length;
                _outBlend = args.OutBlend;
                _playable = _view._motionLayer.Change(args.Clip, args.InBlend);
                _sequenceHandle = _view._sequencePlayer.Play(args.Sequence);
            }

            /// <inheritdoc/>
            public virtual bool Tick(float deltaTime) {
                return _playable.GetTime() >= _duration;
            }

            /// <inheritdoc/>
            public virtual void Exit(ActionPlaybackResult result) {
                _sequenceHandle.Stop();
                _sequenceHandle = default;
                if (result == ActionPlaybackResult.Completed || result == ActionPlaybackResult.Canceled) {
                    _view._returnBlend = _outBlend;
                }

                _playable = default;
            }
        }
    }
}
