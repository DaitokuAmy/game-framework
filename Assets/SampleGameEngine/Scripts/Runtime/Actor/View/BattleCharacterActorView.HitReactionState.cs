using ActionSequencer;
using GameFramework.ActorSystem;
using GameFramework.PlayableSystem;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
        /// <summary>
        /// 上半身に被弾の反動を加算する
        /// </summary>
        private sealed class HitReactionState : IParameterlessActionState {
            private readonly BattleCharacterActorView _view;
            private SequenceHandle _sequenceHandle;

            private AnimationClipPlayable _playable;

            /// <summary>
            /// 被弾を表示するViewを設定する
            /// </summary>
            /// <param name="view">表示を制御するView</param>
            public HitReactionState(BattleCharacterActorView view) {
                _view = view;
            }

            /// <inheritdoc/>
            public void Enter() {
                var action = _view._data.HitReactionAction;
                _playable = _view._reactionLayer.Change(action.Clip, action.InBlend);
                _sequenceHandle = _view._sequencePlayer.Play(action.Sequence);
            }

            /// <inheritdoc/>
            public bool Tick(float deltaTime) {
                return _playable.GetTime() >= _view._data.HitReactionAction.Clip.length;
            }

            /// <inheritdoc/>
            public void Exit(ActionPlaybackResult result) {
                _sequenceHandle.Stop();
                _sequenceHandle = default;
                if (result == ActionPlaybackResult.Completed || result == ActionPlaybackResult.Canceled) {
                    _view._reactionLayer.Change(null, _view._data.HitReactionAction.OutBlend, autoDispose: false);
                }

                _playable = default;
            }
        }
    }
}
