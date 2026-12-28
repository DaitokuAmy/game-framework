using System.Collections.Generic;
using GameFramework;
using SampleGame.Battle.Application;
using SampleGame.Battle.View;
using SampleGame.Core;
using UnityEngine;
using Position = System.Numerics.Vector3;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 防衛戦の表示値を保持し、機体の位置をレーダー座標に変換する
    /// </summary>
    public sealed class HudViewModel : IHudViewModelPort, IHudViewModel {
        private readonly ObservableProperty<(string Rank, int Wave, float Countdown, int Remaining, int Kills, int Score)> _mission = new(default);
        private readonly ObservableProperty<(int Armor, int Maximum, int Integrity)> _health = new(default);
        private readonly ObservableProperty<(string Name, int Ammo, int Capacity, float Reload, float Duration, float Pulse, bool Laser, bool RequiresRelease)> _weapon = new(default);
        private readonly ObservableProperty<(float CommanderHealth, bool Danger)> _warning = new(default);
        private readonly ObservableProperty<(bool Won, bool ArmorLost, string Rank, string Weapon, int Wave, int Kills, int Integrity, int Score)?> _result = new(default);
        private readonly ObservableProperty<float> _resultProgress = new(default);
        private readonly List<(Vector2 Offset, RadarContact Type)> _contacts = new();
        private readonly ObservableEvent _updatedContactsEvent = new();
        private readonly ObservableEvent _hitEvent = new();

        /// <inheritdoc/>
        IReadOnlyObservableProperty<(string Rank, int Wave, float Countdown, int Remaining, int Kills, int Score)> IHudViewModel.Mission => _mission;
        /// <inheritdoc/>
        IReadOnlyObservableProperty<(int Armor, int Maximum, int Integrity)> IHudViewModel.Health => _health;
        /// <inheritdoc/>
        IReadOnlyObservableProperty<(string Name, int Ammo, int Capacity, float Reload, float Duration, float Pulse, bool Laser, bool RequiresRelease)> IHudViewModel.Weapon => _weapon;
        /// <inheritdoc/>
        IReadOnlyObservableProperty<(float CommanderHealth, bool Danger)> IHudViewModel.Warning => _warning;
        /// <inheritdoc/>
        IReadOnlyObservableProperty<(bool Won, bool ArmorLost, string Rank, string Weapon, int Wave, int Kills, int Integrity, int Score)?> IHudViewModel.Result => _result;
        /// <inheritdoc/>
        IReadOnlyObservableProperty<float> IHudViewModel.ResultProgress => _resultProgress;
        /// <inheritdoc/>
        IReadOnlyList<(Vector2 Offset, RadarContact Type)> IHudViewModel.Contacts => _contacts;
        /// <inheritdoc/>
        IReadOnlyObservableEvent IHudViewModel.UpdatedContactsEvent => _updatedContactsEvent;
        /// <inheritdoc/>
        IReadOnlyObservableEvent IHudViewModel.HitEvent => _hitEvent;

        /// <inheritdoc/>
        void IHudViewModelPort.SetBattle(IBattleState state, Vector3 player, Vector3 direction) {
            var weapon = state.Roster.Weapon;
            _mission.Value = (state.Plan.Rank, state.Wave, state.Countdown, state.Remaining, state.Kills, state.Score);
            _health.Value = (state.Armor, state.Roster.Loadout.Armor, state.Integrity);
            var laser = state.Roster.Laser.HasValue;
            var ammo = laser ? Mathf.FloorToInt(state.EnergyRatio * 100) : state.Ammo;
            _weapon.Value = (weapon.Name, ammo, laser ? 100 : weapon.Magazine, state.Reload, weapon.ReloadDuration,
                state.Pulse, laser, state.RequiresRelease);
            if (state.Hit) {
                _hitEvent.Invoke();
            }

            var forward = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            var origin = new Position(player.x, player.y, player.z);
            var health = 0.0f;
            var danger = false;
            _contacts.Clear();
            _contacts.Add((Project(state.Relay), RadarContact.Relay));
            for (var i = 0; i < state.Enemies.Count; i++) {
                var enemy = state.Enemies[i];
                var commander = enemy.Type == DroneType.Commander;
                if (commander) {
                    health = (float)enemy.Health / enemy.MaxHealth;
                }

                var contact = commander ? RadarContact.Commander : enemy.Type == DroneType.Sniper ? RadarContact.Sniper : RadarContact.Striker;
                _contacts.Add((Project(enemy.Position), contact));
                danger |= enemy.WarningRatio > 0.0f && Position.Distance(origin, enemy.Target) < enemy.BlastRadius;
            }

            _warning.Value = (health, danger);
            _updatedContactsEvent.Invoke();

            Vector2 Project(Position position) {
                var delta = new Vector3(position.X, position.Y, position.Z) - player;
                return new Vector2(Vector3.Dot(delta, right), Vector3.Dot(delta, forward));
            }
        }

        /// <inheritdoc/>
        void IHudViewModelPort.SetResult(IBattleState state, float progress) {
            _result.Value ??= (state.Won, state.Armor == 0, state.Plan.Rank, state.Roster.Weapon.Name, state.Wave, state.Kills, state.Integrity, state.Score);
            _resultProgress.Value = progress;
        }
    }
}
