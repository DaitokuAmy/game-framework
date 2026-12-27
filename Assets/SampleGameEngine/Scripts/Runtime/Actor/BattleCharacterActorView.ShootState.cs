using GameFramework.ActorSystem;
using GameFramework.PlayableSystem;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
        /// <summary>
        /// 射撃モーションを再生する
        /// </summary>
        private sealed class ShootState : IActionState<BattleCharacterActorData.ClipActionInfo> {
            private readonly BattleCharacterActorView _view;

            private AnimationClipPlayable _playable;
            private float _duration;
            private float _outBlend;

            /// <summary>
            /// 射撃を表示するViewを設定する
            /// </summary>
            /// <param name="view">表示を制御するView</param>
            public ShootState(BattleCharacterActorView view) {
                _view = view;
            }

            /// <inheritdoc/>
            public void Enter(BattleCharacterActorData.ClipActionInfo args) {
                _duration = args.Clip.length;
                _outBlend = args.OutBlend;
                _playable = _view._weaponLayer.Change(args.Clip, args.InBlend);
            }

            /// <inheritdoc/>
            public bool Tick(float deltaTime) => _playable.GetTime() >= _duration;

            /// <inheritdoc/>
            public void Exit(ActionPlaybackResult result) {
                if (result == ActionPlaybackResult.Completed || result == ActionPlaybackResult.Canceled) {
                    _view._weaponLayer.Change(null, _outBlend, autoDispose: false);
                }

                _playable = default;
            }
        }
    }
}
