using GameFramework;
using GameFramework.UISystem;
using SampleGame.Battle.View;
using SampleGame.Core;
using UnityEngine;
using VContainer;
using Position = System.Numerics.Vector3;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 防衛戦の表示通知を画面用の値とカメラ基準のレーダー座標に変換する
    /// </summary>
    public sealed class DefenseHudScreenPresenter : UIScreenPresenter<DefenseHudUIScreen> {
        [Inject]
        private DefensePresenter _defensePresenter;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/Battle/Prefabs/Screen/pfb_ui_battle_defense_hud_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            _defensePresenter.PresentedEvent.Subscribe(Present).RegisterTo(scope);
            _defensePresenter.ResultPresentedEvent.Subscribe(PresentResult).RegisterTo(scope);
        }

        /// <summary>
        /// 一回の通知で状況表示、警報、戦果を反映する
        /// </summary>
        /// <param name="state">同じ時点の防衛状況</param>
        /// <param name="player">プレイヤーの位置</param>
        /// <param name="direction">照準方向</param>
        private void Present(IDefenseState state, Vector3 player, Vector3 direction) {
            var plan = state.Plan;
            var forward = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            var origin = new Position(player.x, player.y, player.z);
            float health = 0.0f;
            bool danger = false;
            View.SetContact(0, Project(state.Relay), DefenseContact.Relay);
            for (int i = 0; i < state.Drones.Count; i++) {
                var drone = state.Drones[i];
                bool commander = drone.Type == DroneType.Commander;
                if (commander) {
                    health = (float)drone.Health / drone.MaxHealth;
                }

                var contact = commander ? DefenseContact.Commander : drone.Type == DroneType.Sniper ? DefenseContact.Sniper : DefenseContact.Striker;
                View.SetContact(i + 1, Project(drone.Position), contact);
                danger |= drone.Warning && Position.Distance(origin, drone.Target) < (commander ? 4.0f : 2.6f);
            }

            View.ShowSituation(state.Drones.Count + 1, health, danger, state.Hit);
            View.ShowMission(plan.Rank, state.Wave, state.Countdown, state.Remaining, state.Kills, state.Score);
            View.ShowHealth(state.Armor, plan.Armor, state.Integrity);
            View.ShowWeapon(plan.Weapon, state.Ammo, plan.Magazine, state.Reload, plan.ReloadDuration, state.Pulse);

            Vector2 Project(Position position) {
                var delta = new Vector3(position.X, position.Y, position.Z) - player;
                return new Vector2(Vector3.Dot(delta, right), Vector3.Dot(delta, forward));
            }
        }

        /// <summary>
        /// 決着時に表示内容を渡し、カメラと同じ進行率で演出する
        /// </summary>
        /// <param name="state">確定した戦果</param>
        /// <param name="progress">演出の進行率</param>
        private void PresentResult(IDefenseState state, float progress) {
            if (progress == 0.0f) {
                View.ShowResult(state.Won, state.Armor == 0, state.Plan.Rank, state.Plan.Weapon, state.Wave, state.Kills, state.Integrity);
            }

            View.SetResultProgress(progress, state.Score);
        }
    }
}
