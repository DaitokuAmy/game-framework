namespace SampleGameEngine {
    public sealed partial class BattleCharacterActorView {
        /// <summary>
        /// 拘束解除後の起き上がりを再生する
        /// </summary>
        private sealed class RestraintReleaseState : ClipState {
            /// <summary>
            /// 起き上がりを表示する View を受け取る
            /// </summary>
            /// <param name="view">起き上がりを表示する View</param>
            public RestraintReleaseState(BattleCharacterActorView view) : base(view) {
            }
        }
    }
}
