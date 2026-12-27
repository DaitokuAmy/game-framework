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

        private bool _hasDeck;
        private bool _shoot;
        private bool _pulse;

        /// <summary>決着済みか</summary>
        public bool Finished => _defense.State?.Finished == true;

        /// <summary>
        /// 出撃位置に合わせて防衛戦を開始する
        /// </summary>
        /// <param name="plan">出撃条件</param>
        /// <param name="spawn">プレイヤーの開始位置と向き</param>
        /// <param name="stage">出撃するステージ</param>
        public void Start(SortiePlan plan, Transform spawn, IBattleStageMaster stage) {
            _hasDeck = stage.HasDeck;
            _defense.Start(plan, Convert(spawn.position), Convert(spawn.forward));
        }

        /// <summary>
        /// 次のロジック更新に対する武器入力を設定する
        /// </summary>
        /// <param name="shoot">射撃要求</param>
        /// <param name="pulse">パルス要求</param>
        public void SetFireInput(bool shoot, bool pulse) {
            _shoot = shoot;
            _pulse = pulse;
        }

        /// <summary>
        /// プレイヤーとカメラの観測値で防衛戦を進め、決着時に一度だけ記録する
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        public void Tick(float seconds) {
            if (Finished || !_playerActorCoordinator.TryGetPlayerViewPort(_battle.PlayerId, out var player) ||
                !_cameraActorCoordinator.TryGetCameraViewPort(SessionUseCase.BattleCameraId, out var camera)) {
                return;
            }

            var body = player.GetBodyTransform();
            var aim = camera.GetAimRay();
            player.SetAimDirection(aim.direction);
            float range = _shoot ? _weaponSensorGateway.MeasureRange(aim, body) : 0.0f;
            var input = new DefenseInput(Convert(body.position), Convert(aim.origin), Convert(aim.direction), range, _shoot, _pulse);
            _defense.Tick(Mathf.Min(seconds, 0.1f), input);
            _shoot = false;
            _pulse = false;
            var state = _defense.State;
            if (state.Fired) {
                _playerUseCase.Shoot();
            }

            _viewPort.Present(state, body, aim, _hasDeck);
            if (state.Finished) {
                _playerUseCase.Move(Vector2.zero);
                _recordRepository.Record(state.Won, state.Kills, state.Score);
            }
        }

        /// <summary>
        /// 戦闘表示を終了する
        /// </summary>
        public void Hide() => _viewPort.Hide();

        /// <summary>
        /// Unity 座標を判定用に変換する
        /// </summary>
        /// <param name="value">Unity 座標</param>
        private static Position Convert(Vector3 value) => new(value.x, value.y, value.z);
    }
}
