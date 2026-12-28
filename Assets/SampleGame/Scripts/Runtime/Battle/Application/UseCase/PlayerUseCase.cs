using SampleGame.Battle.DomainService;
using Cysharp.Threading.Tasks;
using UnityEngine;
using VContainer;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトル中のプレイヤー操作を処理する
    /// </summary>
    public sealed class PlayerUseCase {
        [Inject]
        private BattleDomainService _battleDomainService;
        [Inject]
        private IPlayerActorCoordinator _playerActorCoordinator;
        [Inject]
        private ICameraActorCoordinator _cameraActorCoordinator;
        [Inject]
        private BattleFlowUseCase _battleFlowUseCase;
        [Inject]
        private WeaponUseCase _weaponUseCase;

        /// <summary>
        /// 成立した拘束攻撃をプレイヤーに反映する
        /// </summary>
        public bool TryStartRestraint() {
            var playerId = _battleDomainService.PlayerId;
            if (playerId == null || _battleFlowUseCase.Finished ||
                !_playerActorCoordinator.TryGetPlayerViewPort(playerId, out var player) ||
                !_battleDomainService.TryStartPlayerRestraint()) {
                return false;
            }

            player.SetMoveInput(Vector3.zero);
            _weaponUseCase.SetFireInput(false, false, false);
            player.PlayRestraint();
            return true;
        }

        /// <summary>
        /// 拘束を解除し、起き上がりの終了を待つ
        /// </summary>
        public async UniTask ReleaseRestraintAsync() {
            var playerId = _battleDomainService.PlayerId;
            if (playerId == null || _battleFlowUseCase.Finished ||
                !_playerActorCoordinator.TryGetPlayerViewPort(playerId, out var player) ||
                !_battleDomainService.TryReleasePlayerRestraint()) {
                return;
            }

            await player.PlayRestraintReleaseAsync();
            _battleDomainService.EndPlayerRestraint();
        }

        /// <summary>
        /// 操作対象のプレイヤーの継続移動入力を設定する
        /// </summary>
        /// <param name="input">カメラ基準の右方向と前方向の入力。ゼロで減速して停止する</param>
        public void Move(Vector2 input) {
            _battleDomainService.SetPlayerMoveInput(new System.Numerics.Vector2(input.x, input.y));
            if (input == Vector2.zero) {
                TickMove();
            }
        }

        /// <summary>
        /// 現在のカメラの向きで継続移動入力を反映する
        /// </summary>
        public void TickMove() {
            var playerId = _battleDomainService.PlayerId;
            if (playerId == null || !_playerActorCoordinator.TryGetPlayerViewPort(playerId, out var playerViewPort)) {
                return;
            }

            var input = _battleDomainService.PlayerMoveInput;
            if (_battleDomainService.IsPlayerInRestraintAction || input == System.Numerics.Vector2.Zero) {
                playerViewPort.SetMoveInput(Vector3.zero);
                return;
            }

            if (!_cameraActorCoordinator.TryGetCameraViewPort(BattleActorIds.Camera, out var cameraViewPort)) {
                return;
            }

            playerViewPort.SetMoveInput(GetMoveDirection(cameraViewPort.GetForward(), input));
        }

        /// <summary>
        /// 接地中のプレイヤーにジャンプを実行させる
        /// </summary>
        public void Jump() {
            var playerId = _battleDomainService.PlayerId;
            if (playerId == null || !_playerActorCoordinator.TryGetPlayerViewPort(playerId, out var playerViewPort) ||
                !_playerActorCoordinator.TryGetPlayerViewModelPort(playerId, out var playerViewModelPort) ||
                !_battleDomainService.TryStartPlayerJump(out var speed)) {
                return;
            }

            playerViewModelPort.SetAirborne(true);
            playerViewPort.Jump(speed);
        }

        /// <summary>
        /// 開始時の移動方向へ回避する。静止時はカメラの前方を使う
        /// </summary>
        public void DodgeRoll() {
            var playerId = _battleDomainService.PlayerId;
            if (playerId == null || !_playerActorCoordinator.TryGetPlayerViewPort(playerId, out var playerViewPort) ||
                !_cameraActorCoordinator.TryGetCameraViewPort(BattleActorIds.Camera, out var cameraViewPort) ||
                !_battleDomainService.TryStartPlayerDodgeRoll(out var distance, out var duration)) {
                return;
            }

            var forward = cameraViewPort.GetForward();
            var input = _battleDomainService.PlayerMoveInput;
            var direction = input == System.Numerics.Vector2.Zero ? forward : GetMoveDirection(forward, input).normalized;
            playerViewPort.DodgeRoll(direction * distance, duration);
            cameraViewPort.FollowDodgeRoll(duration);
        }

        /// <summary>
        /// 接地の観測結果からプレイヤーの状態と表示を更新する
        /// </summary>
        /// <param name="detectedGround">センサーが足元の床を検出したか</param>
        public void ObserveGround(bool detectedGround) {
            var playerId = _battleDomainService.PlayerId;
            if (playerId == null || !_playerActorCoordinator.TryGetPlayerViewPort(playerId, out var playerViewPort) ||
                !_playerActorCoordinator.TryGetPlayerViewModelPort(playerId, out var playerViewModelPort)) {
                return;
            }

            var isGrounded = _battleDomainService.ObservePlayerGround(detectedGround, playerViewPort.GetVerticalVelocity() > 0.0f);
            playerViewModelPort.SetAirborne(!isGrounded);
        }

        /// <summary>
        /// カメラ基準の移動入力をワールド方向に変換する
        /// </summary>
        /// <param name="forward">カメラの水平方向</param>
        /// <param name="input">カメラ基準の移動入力</param>
        private static Vector3 GetMoveDirection(Vector3 forward, System.Numerics.Vector2 input) => Vector3.Cross(Vector3.up, forward) * input.X + forward * input.Y;
    }
}
