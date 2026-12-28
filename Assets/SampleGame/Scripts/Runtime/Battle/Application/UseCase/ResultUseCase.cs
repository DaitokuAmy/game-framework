using SampleGame.Application;
using SampleGame.Battle.DomainService;
using SampleGame.Core;
using UnityEngine;
using VContainer;
using SampleGame.Game.Application;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 戦闘の決着を記録し、戦果の演出を進める
    /// </summary>
    public sealed class ResultUseCase {
        /// <summary>カメラと戦果表示の演出時間（秒）</summary>
        private const float ResultDuration = 3.6f;

        [Inject]
        private IBattleRecordRepository _battleRecordRepository;
        [Inject]
        private BattleProgressDomainService _battleProgressDomainService;
        [Inject]
        private BattleDomainService _battleDomainService;
        [Inject]
        private IPlayerActorCoordinator _playerActorCoordinator;
        [Inject]
        private ICameraActorCoordinator _cameraActorCoordinator;
        [Inject]
        private IRelayActorCoordinator _relayActorCoordinator;
        [Inject]
        private IBattleEffectViewPort _battleEffectViewPort;
        [Inject]
        private IHudViewModelPort _hudViewModelPort;
        [Inject]
        private IUserInputGateway _userInputGateway;

        /// <summary>
        /// 決着した瞬間に一度だけ戦績と演出を反映する
        /// </summary>
        /// <param name="recordBattle">通常プレイの戦績として記録するか</param>
        public void Start(bool recordBattle) {
            var state = _battleProgressDomainService.State;
            if (state?.Finished != true) {
                return;
            }

            _userInputGateway.ReleaseCursor();
            if (!_playerActorCoordinator.TryGetPlayerViewPort(_battleDomainService.PlayerId, out var player)) {
                return;
            }

            _battleDomainService.SetPlayerMoveInput(System.Numerics.Vector2.Zero);
            player.SetMoveInput(Vector3.zero);
            player.ShowResult(state.Won);
            if (recordBattle) {
                _battleRecordRepository.Record(state.Won, state.Kills, state.Score);
            }
            _battleEffectViewPort.EndMusic(state.Won);
            if (!state.Won) {
                var point = state.Integrity == 0 ? new Vector3(state.Relay.X, state.Relay.Y, state.Relay.Z) : player.GetBodyTransform().position;
                _battleEffectViewPort.Explode(point + Vector3.up);
            }

            PresentResult(state, 0.0f);
        }

        /// <summary>
        /// 戦果画面の演出時間を進める
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        public void Tick(float seconds) {
            var state = _battleProgressDomainService.State;
            if (state?.Finished != true || _battleProgressDomainService.ResultElapsed >= ResultDuration || seconds <= 0.0f) {
                return;
            }

            _battleProgressDomainService.TickResult(seconds);
            PresentResult(state, Mathf.Clamp01(_battleProgressDomainService.ResultElapsed / ResultDuration));
        }

        /// <summary>
        /// 決着後は戦闘を進めずカメラと表示を同じ時間で更新する
        /// </summary>
        /// <param name="state">確定した防衛結果</param>
        /// <param name="progress">演出の進行率</param>
        private void PresentResult(IBattleState state, float progress) {
            if (_cameraActorCoordinator.TryGetCameraViewPort(BattleActorIds.Camera, out var camera)) {
                var destroyedRelay = state.Integrity == 0 ? new Vector3(state.Relay.X, state.Relay.Y, state.Relay.Z) : (Vector3?)null;
                camera.SetResultShot(state.Won, destroyedRelay, progress);
            }

            if (state.Integrity == 0 && _relayActorCoordinator.TryGetRelayViewPort(BattleActorIds.Relay, out var relay)) {
                relay.ShowWreck(progress);
            }
            _hudViewModelPort.SetResult(state, progress);
        }
    }
}
