using System.Numerics;
using SampleGame.Battle.Domain;
using SampleGame.Core;

namespace SampleGame.Battle.DomainService {
    /// <summary>
    /// バトルのモデルを初期化し、現在のバトルを管理する
    /// </summary>
    public sealed class BattleDomainService {
        /// <summary>標準の重力で高さ約1mに達するジャンプ初速</summary>
        private const float JumpSpeed = 4.43f;

        private readonly ModelStore _modelStore;

        /// <summary>バトルに参加中のプレイヤー ID。バトルが未初期化ならnull</summary>
        public string PlayerId => _modelStore.Player?.Master.Id;
        /// <summary>プレイヤーの継続移動入力</summary>
        public Vector2 PlayerMoveInput => _modelStore.Player?.MoveInput ?? Vector2.Zero;
        /// <summary>プレイヤーが拘束または起き上がり中か</summary>
        public bool IsPlayerInRestraintAction => _modelStore.Player?.IsInRestraintAction == true;

        /// <summary>
        /// Battle セッションのモデルストアを受け取る
        /// </summary>
        /// <param name="modelStore">バトルのモデルを保持するストア</param>
        internal BattleDomainService(ModelStore modelStore) {
            _modelStore = modelStore;
        }

        /// <summary>
        /// 確定したミッション、ステージ、プレイヤーからバトルのモデルを初期化する
        /// </summary>
        /// <param name="mission">出撃先として確定したミッション</param>
        /// <param name="stage">生成が完了したステージ</param>
        /// <param name="player">バトルに参加するプレイヤーのマスター</param>
        public void InitializeBattle(IBattleMissionMaster mission, IBattleStageMaster stage, IBattlePlayerMaster player) {
            _modelStore.CreateBattle(mission, stage, player);
        }

        /// <summary>
        /// 操作中のプレイヤーの移動入力を更新する
        /// </summary>
        /// <param name="input">カメラ基準の移動入力</param>
        public void SetPlayerMoveInput(Vector2 input) => _modelStore.Player?.SetMoveInput(input);

        /// <summary>
        /// プレイヤーの拘束を開始する
        /// </summary>
        public bool TryStartPlayerRestraint() => _modelStore.Player?.TryStartRestraint() == true;

        /// <summary>
        /// プレイヤーを起き上がりに進める
        /// </summary>
        public bool TryReleasePlayerRestraint() => _modelStore.Player?.TryReleaseRestraint() == true;

        /// <summary>
        /// プレイヤーの拘束と起き上がりを終了する
        /// </summary>
        public void EndPlayerRestraint() => _modelStore.Player?.EndRestraint();

        /// <summary>
        /// 現在のプレイヤーの接地状態を更新する
        /// </summary>
        /// <param name="detectedGround">接地センサーが床を検出したか</param>
        /// <param name="isRising">プレイヤーが上昇中か</param>
        /// <returns>接地状態</returns>
        public bool ObservePlayerGround(bool detectedGround, bool isRising) {
            var player = _modelStore.Player;
            if (player == null) {
                return false;
            }

            player.ObserveGround(detectedGround, isRising);
            return player.IsGrounded;
        }

        /// <summary>
        /// 現在のプレイヤーのジャンプを開始する
        /// </summary>
        /// <param name="speed">成立時に適用するジャンプ初速</param>
        /// <returns>ジャンプが成立した場合はtrue</returns>
        public bool TryStartPlayerJump(out float speed) {
            var started = _modelStore.Player?.TryStartJump() == true;
            speed = started ? JumpSpeed : 0.0f;
            return started;
        }

        /// <summary>
        /// 操作対象の回避を開始する
        /// </summary>
        /// <param name="distance">水平移動距離</param>
        /// <param name="duration">回避動作の秒数</param>
        public bool TryStartPlayerDodgeRoll(out float distance, out float duration) {
            var started = _modelStore.Player?.TryStartDodgeRoll() == true;
            distance = started ? PlayerModel.DodgeRollDistance : 0.0f;
            duration = started ? PlayerModel.DodgeRollDuration : 0.0f;
            return started;
        }

        /// <summary>
        /// 新しい読み込みを始める前に現在のバトルを解除する
        /// </summary>
        public void ClearBattle() => _modelStore.ClearBattle();
    }
}
