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

        /// <summary>
        /// バトルシーンの描画先を受け取る
        /// </summary>
        /// <param name="view">戦場の描画先</param>
        public DefensePresenter(DefenseView view) => _view = view;

        /// <inheritdoc/>
        public void Present(IDefenseState state, Transform player, Ray aim, bool hasDeck) {
            _view.Begin(Convert(state.Relay), player, aim, hasDeck);
            for (int i = 0; i < state.Drones.Count; i++) {
                var drone = state.Drones[i];
                _view.DrawDrone(drone.Id, Convert(drone.Position), drone.Type == DroneType.Sniper, drone.Type == DroneType.Commander, (float)drone.Health / drone.MaxHealth, drone.Flash > 0.0f, Convert(drone.Target), drone.Warning ? drone.Delay : 0.0f);
            }

            for (int i = 0; i < state.Explosions.Count; i++) {
                _view.Explode(Convert(state.Explosions[i]));
            }

            var plan = state.Plan;
            _view.ShowHealth(state.Armor, plan.Armor, state.Integrity);
            _view.ShowWeapon(plan.Weapon, state.Ammo, plan.Magazine, state.Reload, state.Pulse);
            _view.ShowProgress(plan.Rank, state.Wave, state.Remaining, state.Countdown, state.Kills, state.Score, state.Finished, state.Won);
            _view.Submit(state.Fired, state.Hit, Convert(state.Impact), state.Discharged);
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
