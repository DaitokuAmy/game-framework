namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
        /// <summary>
        /// 射撃モーションを再生する
        /// </summary>
        private sealed class ShootState : ClipState {
            /// <summary>
            /// 射撃を表示するViewを設定する
            /// </summary>
            /// <param name="view">表示を制御するView</param>
            public ShootState(BattleCharacterActorView view) : base(view) {
            }
        }
    }
}
