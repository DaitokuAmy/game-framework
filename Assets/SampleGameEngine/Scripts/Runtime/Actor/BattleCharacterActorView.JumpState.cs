namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
        /// <summary>
        /// ジャンプモーションを再生する
        /// </summary>
        private sealed class JumpState : ClipState {
            /// <summary>
            /// ジャンプを表示するViewを設定する
            /// </summary>
            /// <param name="view">表示を制御するView</param>
            public JumpState(BattleCharacterActorView view) : base(view) {
            }
        }
    }
}
