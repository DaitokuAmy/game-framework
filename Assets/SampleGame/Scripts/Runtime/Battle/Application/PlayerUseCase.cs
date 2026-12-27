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

        /// <summary>
        /// 操作対象のプレイヤーに移動入力を反映する
        /// </summary>
        /// <param name="input">カメラ基準の右方向と前方向の入力。ゼロで減速して停止する</param>
        public void Move(Vector2 input) {
            var playerId = _battleDomainService.PlayerId;
            if (playerId == null || !_playerActorCoordinator.TryGetPlayerViewPort(playerId, out var playerViewPort)) {
                return;
            }

            if (input == Vector2.zero) {
                playerViewPort.SetMoveInput(Vector3.zero);
                return;
            }

            if (!_cameraActorCoordinator.TryGetCameraViewPort(SessionUseCase.BattleCameraId, out var cameraViewPort)) {
                return;
            }

            var forward = Vector3.ProjectOnPlane(cameraViewPort.GetForward(), Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            playerViewPort.SetMoveInput(right * input.x + forward * input.y);
        }
    }
}
