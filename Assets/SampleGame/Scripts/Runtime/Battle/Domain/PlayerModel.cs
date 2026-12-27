using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// バトルに参加するプレイヤーのモデル
    /// </summary>
    public sealed class PlayerModel {
        /// <summary>接地観測と上昇状態から確定した接地状態</summary>
        public bool IsGrounded { get; private set; }
        /// <summary>プレイヤーのマスター</summary>
        public IBattlePlayerMaster Master { get; }

        /// <summary>
        /// 確定したプレイヤーのマスターを保持する
        /// </summary>
        /// <param name="master">プレイヤーのマスター</param>
        public PlayerModel(IBattlePlayerMaster master) {
            Master = master;
        }

        /// <summary>
        /// 接地観測を反映する
        /// </summary>
        /// <param name="detectedGround">接地センサーが床を検出したか</param>
        /// <param name="isRising">プレイヤーが上昇中か</param>
        public void ObserveGround(bool detectedGround, bool isRising) => IsGrounded = detectedGround && !isRising;

        /// <summary>
        /// 接地中のプレイヤーをジャンプ開始状態にする
        /// </summary>
        /// <returns>ジャンプが成立した場合はtrue</returns>
        public bool TryStartJump() {
            if (!IsGrounded) {
                return false;
            }

            IsGrounded = false;
            return true;
        }
    }
}
