using ActionSequencer;
using GameFramework.ActorSystem;
using GameFramework.PlayableSystem;

namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
        /// <summary>
        /// 戦果表示中は非ループの終端姿勢を保ち、移動に戻さない
        /// </summary>
        private sealed class ResultState : IBaseState {
            private readonly BattleCharacterActorView _view;
            private SequenceHandle _sequenceHandle;

            /// <summary>勝敗に対応するモーション</summary>
            public BattleCharacterActorData.ClipActionInfo Motion { get; set; }

            /// <summary>
            /// 決着時の姿勢を表示するViewを設定する
            /// </summary>
            /// <param name="view">表示を制御するView</param>
            public ResultState(BattleCharacterActorView view) {
                _view = view;
            }

            /// <inheritdoc/>
            public void Enter() {
                _view._motionLayer.Change(Motion.Clip, Motion.InBlend);
                _sequenceHandle = _view._sequencePlayer.Play(Motion.Sequence);
            }

            /// <inheritdoc/>
            public void Tick(float deltaTime) {
            }

            /// <inheritdoc/>
            public void Exit() {
                _sequenceHandle.Stop();
                _sequenceHandle = default;
            }
        }
    }
}
