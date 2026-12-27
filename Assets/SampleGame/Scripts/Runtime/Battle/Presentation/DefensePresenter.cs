using GameFramework;
using SampleGame.Battle.Application;
using SampleGame.Core;
using SampleGameEngine;
using UnityEngine;
using Position = System.Numerics.Vector3;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 防衛戦の観測値を戦場表示と HUD に反映する
    /// </summary>
    public sealed class DefensePresenter : IDefenseViewPort {
        private readonly DefenseView _view;
        private readonly ObservableEvent<IDefenseState, Vector3, Vector3> _presentedEvent = new();
        private readonly ObservableEvent<IDefenseState, float> _resultPresentedEvent = new();

        /// <summary>表示を更新した防衛状況とレーダーの原点、照準方向</summary>
        public IReadOnlyObservableEvent<IDefenseState, Vector3, Vector3> PresentedEvent => _presentedEvent;
        /// <summary>確定した戦果と演出の進行率</summary>
        public IReadOnlyObservableEvent<IDefenseState, float> ResultPresentedEvent => _resultPresentedEvent;

        /// <summary>
        /// バトルシーンの描画先を受け取る
        /// </summary>
        /// <param name="view">戦場の描画先</param>
        public DefensePresenter(DefenseView view) => _view = view;

        /// <inheritdoc/>
        public void Present(IDefenseState state, Transform player, Ray aim) {
            _view.Begin(Convert(state.Relay), player, aim);
            for (int i = 0; i < state.Drones.Count; i++) {
                var drone = state.Drones[i];
                _view.DrawDrone(drone.Id, Convert(drone.Position), drone.Type == DroneType.Sniper, drone.Type == DroneType.Commander, drone.Flash > 0.0f, Convert(drone.Target), drone.Warning ? drone.Delay : 0.0f);
            }

            for (int i = 0; i < state.Explosions.Count; i++) {
                _view.Explode(Convert(state.Explosions[i]));
            }

            _view.Submit(state.Fired, Convert(state.Impact), state.Discharged, state.Reload / state.Plan.ReloadDuration);
            _presentedEvent.Invoke(state, player.position, aim.direction);
        }

        /// <inheritdoc/>
        public void PresentResult(IDefenseState state, float progress) {
            _view.DrawResult(state.Won, state.Integrity == 0, progress);
            _resultPresentedEvent.Invoke(state, progress);
        }

        /// <inheritdoc/>
        public void Hide() {
            if (_view != null) {
                _view.Hide();
            }
        }

        /// <summary>
        /// 判定座標を描画座標に変換する
        /// </summary>
        /// <param name="value">判定座標</param>
        private static Vector3 Convert(Position value) => new(value.X, value.Y, value.Z);
    }
}
