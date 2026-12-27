using GameFramework.ActorSystem;
using GameFramework.PlayableSystem;
using UnityEngine.Playables;

namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
        /// <summary>
        /// 装填の終了はゲーム側の残り時間に従う
        /// </summary>
        private sealed class ReloadState : IActionState<float> {
            private readonly BattleCharacterActorView _view;

            private bool _finished;

            /// <summary>
            /// 装填を表示するViewを設定する
            /// </summary>
            /// <param name="view">表示を制御するView</param>
            public ReloadState(BattleCharacterActorView view) {
                _view = view;
            }

            /// <inheritdoc/>
            public void Enter(float duration) {
                _finished = false;
                var action = _view._data.ReloadAction;
                var playable = _view._weaponLayer.Change(action.Clip, action.InBlend);
                playable.SetSpeed(action.Clip.length / duration);
            }

            /// <inheritdoc/>
            public bool Tick(float deltaTime) => _finished;

            /// <inheritdoc/>
            public void Exit(ActionPlaybackResult result) {
                if (result == ActionPlaybackResult.Completed || result == ActionPlaybackResult.Canceled) {
                    _view._weaponLayer.Change(null, _view._data.ReloadAction.OutBlend, autoDispose: false);
                }
            }

            /// <summary>
            /// 次の Tick で装填を完了する
            /// </summary>
            public void Finish() => _finished = true;
        }
    }
}
