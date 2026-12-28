using SampleGame.Battle.DomainService;
using UnityEngine;
using VContainer;
using Position = System.Numerics.Vector3;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 戦闘を進め、敵機、武器、中継機とHUDに更新結果を反映する
    /// </summary>
    public sealed class BattleFlowUseCase {
        private readonly EnemyActorProcessor _enemyActorProcessor;
        private readonly WeaponActorProcessor _weaponActorProcessor;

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

        /// <summary>決着済みか</summary>
        public bool Finished => _battleProgressDomainService.State?.Finished == true;

        /// <summary>
        /// 敵機と主武器の表示、接触判定に使う操作先を受け取る
        /// </summary>
        /// <param name="enemyActorCoordinator">敵機の管理先</param>
        /// <param name="weaponActorCoordinator">主武器の管理先</param>
        /// <param name="weaponSensorGateway">武器の接触判定</param>
        /// <param name="projectileViewPort">飛翔体の表示先</param>
        public BattleFlowUseCase(IEnemyActorCoordinator enemyActorCoordinator, IWeaponActorCoordinator weaponActorCoordinator, IWeaponSensorGateway weaponSensorGateway, IProjectileViewPort projectileViewPort) {
            _enemyActorProcessor = new EnemyActorProcessor(enemyActorCoordinator, weaponSensorGateway);
            _weaponActorProcessor = new WeaponActorProcessor(weaponActorCoordinator, weaponSensorGateway, projectileViewPort);
        }

        /// <summary>
        /// プレイヤーとカメラの観測値で戦闘を進める
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <returns>この更新で決着した場合はtrue</returns>
        public bool Tick(float seconds) {
            while (seconds > 0.1f) {
                if (TickStep(0.1f)) {
                    return true;
                }
                _battleProgressDomainService.ContinueWeaponInput();
                seconds -= 0.1f;
            }
            return TickStep(seconds);
        }

        /// <summary>
        /// 分割した時間内の射線判定、戦況と表示を同期する
        /// </summary>
        /// <param name="seconds">今回の更新秒数</param>
        private bool TickStep(float seconds) {
            if (Finished) {
                return false;
            }

            if (!_playerActorCoordinator.TryGetPlayerViewPort(_battleDomainService.PlayerId, out var player) ||
                !_cameraActorCoordinator.TryGetCameraViewPort(BattleActorIds.Camera, out var camera)) {
                return false;
            }

            var body = player.GetBodyTransform();
            var aim = camera.GetAimRay();
            if (!_battleDomainService.IsPlayerInRestraintAction) {
                player.SetAimDirection(aim.direction);
            }
            var previousArmor = _battleProgressDomainService.State.Armor;
            var wasReloading = _battleProgressDomainService.State.Reload > 0.0f;
            var laser = _battleProgressDomainService.State.Roster.Laser;
            var targetId = laser.HasValue
                ? _weaponActorProcessor.FindBeamTarget(_battleDomainService.PlayerId, body, aim, laser.Value.Range)
                : null;
            _battleProgressDomainService.Tick(seconds, Convert(body.position), targetId);
            var state = _battleProgressDomainService.State;
            if (state.Finished) {
                _battleDomainService.EndPlayerRestraint();
                _weaponActorProcessor.Hide(_battleDomainService.PlayerId);
                _battleEffectViewPort.Clear();
                _enemyActorProcessor.Hide();
                return true;
            }

            if (state.Armor < previousArmor && !_battleDomainService.IsPlayerInRestraintAction) {
                player.ReactToHit();
            }

            _enemyActorProcessor.Present(state, body.position);
            _weaponActorProcessor.Present(_battleDomainService.PlayerId, state, player, aim, wasReloading);
            if (state.Discharged) {
                _battleEffectViewPort.Pulse(body.position, state.PulseRadius);
            }

            if (_relayActorCoordinator.TryGetRelayViewPort(BattleActorIds.Relay, out var relay)) {
                relay.Present(state.Integrity);
            }

            for (var i = 0; i < state.Explosions.Count; i++) {
                var point = state.Explosions[i];
                _battleEffectViewPort.Explode(new Vector3(point.X, point.Y, point.Z));
            }
            _hudViewModelPort.SetBattle(state, body.position, aim.direction);
            return false;
        }

        /// <summary>
        /// Unity 座標を判定用に変換する
        /// </summary>
        /// <param name="value">Unity 座標</param>
        private static Position Convert(Vector3 value) => new(value.x, value.y, value.z);
    }
}
