using GameFramework.ActorSystem;
using GameFramework.PlayableSystem;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
            /// <summary>
            /// 倒れ込みの後に拘束中のループを維持する
            /// </summary>
        private sealed class RestraintState : IParameterlessActionState {
            private readonly BattleCharacterActorView _view;
            private AnimationClipPlayable _enterPlayable;

            /// <summary>
            /// 拘束を表示する View を受け取る
            /// </summary>
            /// <param name="view">拘束を表示する View</param>
            public RestraintState(BattleCharacterActorView view) {
                _view = view;
            }

            /// <inheritdoc/>
            public void Enter() => _enterPlayable = _view._motionLayer.Change(_view._data.RestraintEnter, 0.1f);

            /// <inheritdoc/>
            public bool Tick(float deltaTime) {
                if (_enterPlayable.IsValid() && _enterPlayable.GetTime() >= _view._data.RestraintEnter.length) {
                    _view._motionLayer.Change(_view._data.RestraintLoop, 0.15f);
                    _enterPlayable = default;
                }
                return false;
            }

            /// <inheritdoc/>
            public void Exit(ActionPlaybackResult result) => _enterPlayable = default;
        }
    }
}
