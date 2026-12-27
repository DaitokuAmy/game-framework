using SampleGame.Battle.DomainService;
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

        private Vector2 _moveInput;

        /// <summary>
        /// 操作対象のプレイヤーの継続移動入力を設定する
        /// </summary>
        /// <param name="input">カメラ基準の右方向と前方向の入力。ゼロで減速して停止する</param>
        public void Move(Vector2 input) {
            _moveInput = input;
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

            if (_moveInput == Vector2.zero) {
                playerViewPort.SetMoveInput(Vector3.zero);
                return;
            }

            if (!_cameraActorCoordinator.TryGetCameraViewPort(SessionUseCase.BattleCameraId, out var cameraViewPort)) {
                return;
            }

            var forward = cameraViewPort.GetForward();
            var right = Vector3.Cross(Vector3.up, forward);
            playerViewPort.SetMoveInput(right * _moveInput.x + forward * _moveInput.y);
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
        /// 操作対象のプレイヤーに射撃を指示する
        /// </summary>
        public void Shoot() {
            var playerId = _battleDomainService.PlayerId;
            if (playerId != null && _playerActorCoordinator.TryGetPlayerViewPort(playerId, out var playerViewPort)) {
                playerViewPort.Shoot();
            }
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
    }
}
