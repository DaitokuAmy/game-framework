using System.Numerics;
using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// バトルに参加するプレイヤーのモデル
    /// </summary>
    public sealed class PlayerModel {
        /// <summary>回避開始から操作を再開するまでの秒数</summary>
        public const float DodgeRollDuration = 0.82f;
        /// <summary>障害物がない場合の回避距離（m）</summary>
        public const float DodgeRollDistance = 4.0f;

        /// <summary>回避開始から次の回避を受け付けるまでの秒数</summary>
        private const float DodgeRollInterval = 1.2f;

        private float _dodgeRollElapsed = DodgeRollInterval;

        /// <summary>カメラ基準の継続移動入力</summary>
        public Vector2 MoveInput { get; private set; }
        /// <summary>回避動作中か</summary>
        public bool IsDodging => _dodgeRollElapsed < DodgeRollDuration;
        /// <summary>敵の攻撃をすり抜けられる区間か</summary>
        public bool IsEvading => _dodgeRollElapsed >= 0.1f && _dodgeRollElapsed < 0.52f;
        /// <summary>残り装甲</summary>
        public int Armor { get; private set; }
        /// <summary>接地観測と上昇状態から確定した接地状態</summary>
        public bool IsGrounded { get; private set; }
        /// <summary>拘束中か</summary>
        public bool IsRestrained { get; private set; }
        /// <summary>起き上がり中か</summary>
        public bool IsGettingUp { get; private set; }
        /// <summary>拘束または起き上がり中か</summary>
        public bool IsInRestraintAction => IsRestrained || IsGettingUp;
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
        /// 次の入力まで移動方向を保持する
        /// </summary>
        /// <param name="input">右方向と前方向の入力値</param>
        public void SetMoveInput(Vector2 input) => MoveInput = input;

        /// <summary>
        /// 成立した拘束を開始する
        /// </summary>
        public bool TryStartRestraint() {
            if (!IsGrounded || IsEvading || IsInRestraintAction || Armor <= 0) {
                return false;
            }

            IsRestrained = true;
            _dodgeRollElapsed = DodgeRollInterval;
            return true;
        }

        /// <summary>
        /// 拘束を解除して起き上がりに移る
        /// </summary>
        public bool TryReleaseRestraint() {
            if (!IsRestrained || Armor <= 0) {
                return false;
            }

            IsRestrained = false;
            IsGettingUp = true;
            return true;
        }

        /// <summary>
        /// 拘束と起き上がりを終了する
        /// </summary>
        public void EndRestraint() {
            IsRestrained = false;
            IsGettingUp = false;
        }

        /// <summary>
        /// 装備に合わせて装甲を初期化または補充する
        /// </summary>
        /// <param name="amount">補充量</param>
        /// <param name="maximum">装甲の上限</param>
        public void RestoreArmor(int amount, int maximum) => Armor = System.Math.Min(maximum, Armor + amount);

        /// <summary>
        /// 攻撃による装甲の減少を反映する
        /// </summary>
        /// <param name="power">攻撃の威力</param>
        public void TakeDamage(int power) => Armor = System.Math.Max(0, Armor - System.Math.Max(0, power));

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
            if (!IsGrounded || IsDodging || IsInRestraintAction) {
                return false;
            }

            IsGrounded = false;
            return true;
        }

        /// <summary>
        /// 接地中で再使用可能なら回避を開始する
        /// </summary>
        public bool TryStartDodgeRoll() {
            if (!IsGrounded || _dodgeRollElapsed < DodgeRollInterval || Armor <= 0 || IsInRestraintAction) {
                return false;
            }

            _dodgeRollElapsed = 0.0f;
            return true;
        }

        /// <summary>
        /// 回避と再使用待ちの時間を進める
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        public void TickDodgeRoll(float seconds) {
            _dodgeRollElapsed = System.Math.Min(DodgeRollInterval, _dodgeRollElapsed + System.Math.Max(0.0f, seconds));
        }
    }
}
