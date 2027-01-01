using System;
using GameFramework;
using GameFramework.CollisionSystem;
using SampleGame.Battle.Application;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// プレイヤーの接触観測を更新し、結果を UseCase に渡す
    /// </summary>
    public sealed class PlayerContactSensorGateway : IPlayerContactSensorGateway, IDisposable {
        private readonly UpdateScheduler _scheduler;
        private readonly PlayerUseCase _playerUseCase;

        private IDisposable _registration;

        /// <summary>
        /// 観測の更新先と通知先を受け取る
        /// </summary>
        /// <param name="scheduler">バトルの更新スケジューラー</param>
        /// <param name="playerUseCase">接地の観測結果を受け取る UseCase</param>
        public PlayerContactSensorGateway(UpdateScheduler scheduler, PlayerUseCase playerUseCase) {
            _scheduler = scheduler;
            _playerUseCase = playerUseCase;
        }

        /// <inheritdoc/>
        public void Enable(Transform body) {
            Disable();
            if (!body.TryGetComponent<CharacterController>(out var controller)) {
                throw new InvalidOperationException("Player ground observation requires a CharacterController on the Body.");
            }

            var sensor = new ContactSensor<SurfaceHit>(new PlayerGroundContactQuery(controller));
            Observe(sensor);
            _registration = _scheduler.RegisterLateUpdate(LateUpdateOrder.EventReceiver, () => {
                if (Time.timeScale > 0.0f) {
                    Observe(sensor);
                }
            });
        }

        /// <inheritdoc/>
        public void Disable() {
            _registration?.Dispose();
            _registration = null;
        }

        /// <inheritdoc/>
        public void Dispose() => Disable();

        /// <summary>
        /// 接地の観測結果を UseCase に渡す
        /// </summary>
        /// <param name="sensor">プレイヤーの接地センサー</param>
        private void Observe(ContactSensor<SurfaceHit> sensor) {
            sensor.Tick();
            _playerUseCase.ObserveGround(sensor.Current?.HasDetection == true);
        }
    }
}
