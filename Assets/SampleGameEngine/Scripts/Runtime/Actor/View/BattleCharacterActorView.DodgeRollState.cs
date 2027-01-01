using ActionSequencer;
using GameFramework.ActorSystem;
using GameFramework.PlayableSystem;
using UnityEngine;
using UnityEngine.Playables;

namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
        /// <summary>
        /// 踏み切りから起き上がりまでの移動を全身モーションに合わせる
        /// </summary>
        private sealed class DodgeRollState : IActionState<(Vector3 Travel, float Duration)> {
            // クリップの腰の前進量を正規化した累積距離。差分を Body に渡す。
            private static readonly AnimationCurve DistanceRatio = new(
                new Keyframe(0.0f, 0.0f, 0.2f, 0.2f),
                new Keyframe(0.12f, 0.06f, 0.9f, 0.9f),
                new Keyframe(0.48f, 0.675f, 1.8f, 1.8f),
                new Keyframe(0.72f, 0.89f, 0.6f, 0.6f),
                new Keyframe(1.0f, 1.0f, 0.15f, 0.15f));

            private readonly BattleCharacterActorView _view;
            private SequenceHandle _sequenceHandle;

            private Vector3 _travel;
            private float _duration;
            private float _elapsed;
            private float _previousRatio;

            /// <summary>
            /// 回避を再生するキャラクターを設定する
            /// </summary>
            /// <param name="view">操作するキャラクター</param>
            public DodgeRollState(BattleCharacterActorView view) => _view = view;

            /// <inheritdoc/>
            public void Enter((Vector3 Travel, float Duration) args) {
                _travel = args.Travel;
                _duration = args.Duration;
                _elapsed = 0.0f;
                _previousRatio = 0.0f;
                var action = _view._data.DodgeRollAction;
                var playable = _view._motionLayer.Change(action.Clip, action.InBlend);
                var speed = action.Clip.length / _duration;
                playable.SetSpeed(speed);
                _sequenceHandle = _view._sequencePlayer.Play(action.Sequence, timeScaleMultiplier: speed);
                _view._weaponLayer.SetWeight(0.0f);
                _view._reactionLayer.SetWeight(0.0f);
            }

            /// <inheritdoc/>
            public bool Tick(float deltaTime) {
                deltaTime = Mathf.Min(deltaTime, 0.1f);
                _elapsed += deltaTime;
                var ratio = DistanceRatio.Evaluate(Mathf.Clamp01(_elapsed / _duration));
                _view._movementComponent.SetActionDisplacement(_travel * (ratio - _previousRatio));
                _previousRatio = ratio;
                return _elapsed >= _duration;
            }

            /// <inheritdoc/>
            public void Exit(ActionPlaybackResult result) {
                _sequenceHandle.Stop();
                _sequenceHandle = default;
                _view._weaponLayer.SetWeight(1.0f);
                _view._reactionLayer.SetWeight(1.0f);
                if (result == ActionPlaybackResult.Completed || result == ActionPlaybackResult.Canceled) {
                    _view._returnBlend = _view._data.DodgeRollAction.OutBlend;
                }
            }
        }
    }
}
