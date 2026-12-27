using GameFramework.ActorSystem;
using GameFramework.PlayableSystem;

namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
        /// <summary>
        /// 基礎の移動モーションを再生する
        /// </summary>
        private sealed class LocomotionState : IBaseState {
            private readonly BattleCharacterActorView _view;

            /// <summary>
            /// 移動表示の対象を設定する
            /// </summary>
            /// <param name="view">表示を制御するView</param>
            public LocomotionState(BattleCharacterActorView view) {
                _view = view;
            }

            /// <inheritdoc/>
            public void Enter() {
                _view._locomotion = _view._motionLayer.Change(_view._data.LocomotionController, _view._returnBlend);
                _view._returnBlend = 0.0f;
                _view.ApplyLocomotionParameters();
            }

            /// <inheritdoc/>
            public void Tick(float deltaTime) {
                _view.ApplyLocomotionParameters();
            }

            /// <inheritdoc/>
            public void Exit() {
                _view._locomotion = default;
            }
        }
    }
}
