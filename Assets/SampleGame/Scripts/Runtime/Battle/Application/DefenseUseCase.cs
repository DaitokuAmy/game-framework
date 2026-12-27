using SampleGame.Application;
using SampleGame.Battle.DomainService;
using SampleGame.Core;
using UnityEngine;
using VContainer;
using Position = System.Numerics.Vector3;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 防衛戦の入力、射撃、表示、戦績保存を進める
    /// </summary>
    public sealed class DefenseUseCase {
        /// <summary>カメラと戦果表示の演出時間（秒）</summary>
        private const float ResultDuration = 3.6f;

        [Inject]
        private DefenseDomainService _defense;
        [Inject]
        private BattleDomainService _battle;
        [Inject]
        private IPlayerActorCoordinator _playerActorCoordinator;
        [Inject]
        private ICameraActorCoordinator _cameraActorCoordinator;
        [Inject]
        private PlayerUseCase _playerUseCase;
        [Inject]
        private IDefenseViewPort _viewPort;
        [Inject]
        private IDefenseRecordRepository _recordRepository;
        [Inject]
        private IWeaponSensorGateway _weaponSensorGateway;

        private bool _shoot;
        private bool _pulse;
        private bool _reload;
        private float _resultTime;

        /// <summary>決着済みか</summary>
        public bool Finished => _defense.State?.Finished == true;

        /// <summary>
        /// 出撃位置に合わせて防衛戦を開始する
        /// </summary>
        /// <param name="plan">出撃条件</param>
        /// <param name="stage">防衛地点と進入口を提供するステージ</param>
        public void Start(SortiePlan plan, IStageActorViewPort stage) {
            var approaches = new[] { ReadPosition("approach_front"), ReadPosition("approach_right"), ReadPosition("approach_left") };
            _resultTime = 0.0f;
            _defense.Start(plan, ReadPosition("relay"), approaches);

            Position ReadPosition(string key) {
                if (!stage.TryGetLocatorPose(key, out var pose)) {
                    throw new System.InvalidOperationException($"防衛戦のロケーターがありません: {key}");
                }

                return Convert(pose.position);
            }
        }

        /// <summary>
        /// 次のロジック更新に対する武器入力を設定する
        /// </summary>
        /// <param name="shoot">射撃要求</param>
        /// <param name="pulse">パルス要求</param>
        /// <param name="reload">手動装填要求</param>
        public void SetFireInput(bool shoot, bool pulse, bool reload) {
            _shoot = shoot;
            _pulse = pulse;
            _reload = reload;
        }

        /// <summary>
        /// プレイヤーとカメラの観測値で防衛戦を進め、決着時に一度だけ記録する
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        public void Tick(float seconds) {
            if (Finished) {
                if (_resultTime < ResultDuration && seconds > 0.0f) {
                    _resultTime = Mathf.Min(_resultTime + seconds, ResultDuration);
                    PresentResult(_defense.State, _resultTime / ResultDuration);
                }

                return;
            }

            if (!_playerActorCoordinator.TryGetPlayerViewPort(_battle.PlayerId, out var player) ||
                !_cameraActorCoordinator.TryGetCameraViewPort(SessionUseCase.BattleCameraId, out var camera)) {
                return;
            }

            var body = player.GetBodyTransform();
            var aim = camera.GetAimRay();
            player.SetAimDirection(aim.direction);
            float range = _shoot ? _weaponSensorGateway.MeasureRange(aim, body) : 0.0f;
            var input = new DefenseInput(Convert(body.position), Convert(aim.origin), Convert(aim.direction), range, _shoot, _pulse, _reload);
            int previousArmor = _defense.State.Armor;
            bool wasReloading = _defense.State.Reload > 0.0f;
            _defense.Tick(Mathf.Min(seconds, 0.1f), input);
            _shoot = false;
            _pulse = false;
            _reload = false;
            var state = _defense.State;
            if (state.Finished) {
                _playerUseCase.Move(Vector2.zero);
                player.ShowResult(state.Won);
                _recordRepository.Record(state.Won, state.Kills, state.Score);
                PresentResult(state, 0.0f);
                return;
            }

            if (wasReloading && state.Reload <= 0.0f) {
                player.EndReload();
            }

            if (state.Fired) {
                _playerUseCase.Shoot();
            }

            if (!wasReloading && state.Reload > 0.0f) {
                player.Reload(state.Plan.ReloadDuration);
            }

            if (state.Armor < previousArmor) {
                player.ReactToHit();
            }

            _viewPort.Present(state, body, aim);
        }

        /// <summary>
        /// 戦闘表示を終了する
        /// </summary>
        public void Hide() => _viewPort.Hide();

        /// <summary>
        /// 決着後は戦闘を進めずカメラと表示を同じ時間で更新する
        /// </summary>
        /// <param name="state">確定した防衛結果</param>
        /// <param name="progress">演出の進行率</param>
        private void PresentResult(IDefenseState state, float progress) {
            if (_cameraActorCoordinator.TryGetCameraViewPort(SessionUseCase.BattleCameraId, out var camera)) {
                Vector3? destroyedRelay = state.Integrity == 0 ? new Vector3(state.Relay.X, state.Relay.Y, state.Relay.Z) : null;
                camera.SetResultShot(state.Won, destroyedRelay, progress);
            }

            _viewPort.PresentResult(state, progress);
        }

        /// <summary>
        /// Unity 座標を判定用に変換する
        /// </summary>
        /// <param name="value">Unity 座標</param>
        private static Position Convert(Vector3 value) => new(value.x, value.y, value.z);
    }
}
