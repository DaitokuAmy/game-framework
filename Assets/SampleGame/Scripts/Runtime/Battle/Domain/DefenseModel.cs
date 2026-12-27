using System;
using System.Collections.Generic;
using System.Numerics;
using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// 中継機を巡る攻防と三波の進行を管理する
    /// </summary>
    public sealed class DefenseModel : IDefenseState {
        /// <summary>最終波</summary>
        private const int FinalWave = 3;

        private readonly List<DroneContact> _drones = new();
        private readonly List<Vector3> _explosions = new();
        private readonly int _initialCount;
        private readonly int _sniperInterval;
        private readonly float _approachHeight;
        private readonly Vector3[] _approaches;

        private int _pending;
        private int _serial;
        private int _points;
        private float _spawnDelay;
        private float _shotDelay;
        private float _elapsed;

        /// <inheritdoc/>
        public SortiePlan Plan { get; }
        /// <inheritdoc/>
        public Vector3 Relay { get; }
        /// <inheritdoc/>
        public int Wave { get; private set; }
        /// <inheritdoc/>
        public int Remaining => _pending + _drones.Count;
        /// <inheritdoc/>
        public float Countdown { get; private set; }
        /// <inheritdoc/>
        public int Integrity { get; private set; }
        /// <inheritdoc/>
        public int Armor { get; private set; }
        /// <inheritdoc/>
        public int Ammo { get; private set; }
        /// <inheritdoc/>
        public float Reload { get; private set; }
        /// <inheritdoc/>
        public float Pulse { get; private set; }
        /// <inheritdoc/>
        public int Kills { get; private set; }
        /// <inheritdoc/>
        public int Score => _points + (Won ? (Integrity + Armor) * (Plan.Difficulty + 1) * 5 : 0);
        /// <inheritdoc/>
        public bool Finished => Integrity <= 0 || Armor <= 0 || Won;
        /// <inheritdoc/>
        public bool Won => Wave == FinalWave && Remaining == 0 && Armor > 0 && Integrity > 0;
        /// <inheritdoc/>
        public bool Fired { get; private set; }
        /// <inheritdoc/>
        public bool Hit { get; private set; }
        /// <inheritdoc/>
        public bool Discharged { get; private set; }
        /// <inheritdoc/>
        public Vector3 Impact { get; private set; }
        /// <inheritdoc/>
        public IReadOnlyList<DroneContact> Drones => _drones;
        /// <inheritdoc/>
        public IReadOnlyList<Vector3> Explosions => _explosions;

        /// <summary>
        /// ステージから中継機と進入口の位置を受け取り、第一波を待機させる
        /// </summary>
        /// <param name="plan">出撃条件</param>
        /// <param name="initialCount">第一波の機数</param>
        /// <param name="sniperInterval">狙撃機を投入する間隔（機数）</param>
        /// <param name="approachHeight">接近時に上乗せする飛行高度</param>
        /// <param name="relay">防衛地点</param>
        /// <param name="approaches">敵の進入口の座標一覧</param>
        public DefenseModel(SortiePlan plan, int initialCount, int sniperInterval, float approachHeight, Vector3 relay, Vector3[] approaches) {
            Plan = plan;
            _approachHeight = approachHeight;
            Armor = plan.Armor;
            Ammo = plan.Magazine;
            Integrity = 100;
            _initialCount = Math.Max(1, initialCount);
            _sniperInterval = Math.Max(2, sniperInterval);
            if (approaches == null || approaches.Length == 0) {
                throw new ArgumentException("進入口が必要です", nameof(approaches));
            }

            _approaches = (Vector3[])approaches.Clone();
            Relay = relay;
            Countdown = 1.5f;
        }

        /// <summary>
        /// 出現、射撃、敵の攻撃、波の終了を順に処理する
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <param name="input">位置、照準、武器入力</param>
        public void Tick(float seconds, in DefenseInput input) {
            Fired = false;
            Hit = false;
            Discharged = false;
            _explosions.Clear();
            if (Finished || seconds <= 0.0f) {
                return;
            }

            _elapsed += seconds;
            Spawn(seconds);
            Fire(seconds, input);
            Advance(seconds, input.Player);
            if (input.Player.Y < -4.0f) {
                Armor = 0;
            }

            if (!Finished && Countdown <= 0.0f && Remaining == 0) {
                Countdown = 3.5f;
                Armor = Math.Min(Plan.Armor, Armor + 25);
                Integrity = Math.Min(100, Integrity + 12);
                Ammo = Plan.Magazine;
                Reload = 0.0f;
            }
        }

        /// <summary>
        /// 進入口を五機ごとに切り替えて編隊を展開する
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        private void Spawn(float seconds) {
            if (Countdown > 0.0f) {
                Countdown = Math.Max(0.0f, Countdown - seconds);
                if (Countdown > 0.0f) {
                    return;
                }

                Wave++;
                _pending = _initialCount + 4 * (Wave - 1);
                _spawnDelay = 0.0f;
            }

            _spawnDelay -= seconds;
            if (_pending <= 0 || _spawnDelay > 0.0f) {
                return;
            }

            int index = _initialCount + 4 * (Wave - 1) - _pending;
            var lane = _approaches[index / 5 % _approaches.Length] - Relay;
            float angle = MathF.Atan2(lane.X, lane.Z) + (index % 5 - 2) * 0.155f;
            bool commander = Wave == FinalWave && index == 0;
            bool sniper = (index + 1) % _sniperInterval == 0;
            var type = commander ? DroneType.Commander : sniper ? DroneType.Sniper : DroneType.Striker;
            int health = (int)((commander ? 700 : sniper ? 72 : 38) * (0.78f + 0.21f * Plan.Difficulty));
            var offset = new Vector3(MathF.Sin(angle), 0.0f, MathF.Cos(angle)) * (new Vector2(lane.X, lane.Z).Length() + index % 4 * 1.7f);
            offset.Y = commander ? 5.0f : sniper ? 4.0f : 1.8f + index % 3 * 0.55f;
            _drones.Add(new DroneContact {
                Id = ++_serial,
                Type = type,
                Position = Relay + offset,
                Health = health,
                MaxHealth = health,
                Delay = 4.0f + index % 3
            });
            _pending--;
            _spawnDelay += index % 5 == 4 ? 1.6f : 0.19f;
        }

        /// <summary>
        /// 装填と再使用時間を更新し、使用可能な武器の攻撃を確定する
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <param name="input">位置、照準、武器入力</param>
        private void Fire(float seconds, in DefenseInput input) {
            Pulse = Math.Max(0.0f, Pulse - seconds);
            _shotDelay -= seconds;
            if (Reload > 0.0f) {
                Reload = Math.Max(0.0f, Reload - seconds);
                if (Reload == 0.0f) {
                    Ammo = Plan.Magazine;
                }
            }

            if (input.Reload && Ammo < Plan.Magazine && Reload <= 0.0f) {
                Reload = Plan.ReloadDuration;
            }

            if (input.Pulse && Pulse <= 0.0f) {
                Discharged = true;
                Pulse = 9.0f;
                Blast(input.Player, 16.0f, 130);
            }

            if (Reload > 0.0f || !input.Shoot || _shotDelay > 0.0f || Ammo == 0) {
                return;
            }

            Fired = true;
            _shotDelay = Plan.Interval + Math.Max(-Math.Min(seconds, Plan.Interval * 0.5f), _shotDelay);
            if (--Ammo == 0) {
                Reload = Plan.ReloadDuration;
            }

            var direction = input.Direction;
            Impact = input.Origin + direction * input.Range;
            float best = float.MaxValue;
            int target = -1;
            for (int i = 0; i < _drones.Count; i++) {
                var drone = _drones[i];
                var offset = drone.Position - input.Origin;
                float depth = Vector3.Dot(offset, direction);
                float distance = (offset - direction * depth).Length();
                float radius = drone.Type == DroneType.Commander ? 2.5f : 0.85f;
                float cost = Math.Max(0.0f, distance - radius) + depth * 0.017f;
                if (depth > 0.0f && depth <= input.Range && distance < radius + depth * 0.08f && cost < best) {
                    best = cost;
                    target = i;
                }
            }

            if (target >= 0) {
                Hit = true;
                Impact = _drones[target].Position;
                if (Plan.Role == SortieRole.AirRaider) {
                    Blast(Impact, 4.5f, Plan.Power);
                    _explosions.Add(Impact);
                }
                else {
                    Damage(target, Plan.Power);
                }
            }
        }

        /// <summary>
        /// 球内の機体へまとめてダメージを与える
        /// </summary>
        /// <param name="center">中心</param>
        /// <param name="radius">有効半径</param>
        /// <param name="power">威力</param>
        private void Blast(Vector3 center, float radius, int power) {
            for (int i = _drones.Count - 1; i >= 0; i--) {
                if (Vector3.DistanceSquared(center, _drones[i].Position) <= radius * radius) {
                    Damage(i, power);
                }
            }
        }

        /// <summary>
        /// 被弾を反映し、撃破なら戦果を計上する
        /// </summary>
        /// <param name="index">対象の一覧位置</param>
        /// <param name="power">威力</param>
        private void Damage(int index, int power) {
            var drone = _drones[index];
            drone.Health -= power;
            drone.Flash = 0.1f;
            if (drone.Health > 0) {
                _drones[index] = drone;
                return;
            }

            Kills++;
            _points += (Plan.Difficulty + 1) * (drone.Type == DroneType.Commander ? 1500 : drone.Type == DroneType.Sniper ? 200 : 100);
            _explosions.Add(drone.Position);
            _drones.RemoveAt(index);
        }

        /// <summary>
        /// 突撃機は中継機へ突入し、狙撃機と指揮機は予告した地点を爆撃する
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <param name="player">プレイヤーの足元</param>
        private void Advance(float seconds, Vector3 player) {
            for (int i = _drones.Count - 1; i >= 0 && Armor > 0 && Integrity > 0; i--) {
                var drone = _drones[i];
                bool striker = drone.Type == DroneType.Striker;
                bool commander = drone.Type == DroneType.Commander;
                var inward = Relay - drone.Position;
                inward.Y = 0.0f;
                float distance = inward.Length();
                float speed = (2.1f + Wave * 0.22f + Plan.Difficulty * 0.42f) * seconds;
                float phase = _elapsed * 2.4f + drone.Id * 3.7f;
                drone.Flash = Math.Max(0.0f, drone.Flash - seconds);
                if (distance > (striker ? 1.4f : 12.0f)) {
                    drone.Position += inward / distance * speed;
                }
                else if (striker) {
                    Integrity = Math.Max(0, Integrity - 10 - Plan.Difficulty * 3);
                    _explosions.Add(drone.Position);
                    _drones.RemoveAt(i);
                    continue;
                }
                else {
                    drone.Position += Vector3.Cross(Vector3.UnitY, inward) * (seconds * 0.19f);
                }

                float clearance = Math.Min(_approachHeight, distance * 0.22f);
                drone.Position.Y = Relay.Y + clearance + (striker ? 1.5f + distance * 0.03f : commander ? 4.5f : 3.3f) + MathF.Sin(phase) * 0.42f;
                if (!striker) {
                    bool warning = drone.Warning;
                    drone.Delay -= seconds;
                    if (!warning && drone.Warning) {
                        drone.Target = player;
                    }

                    if (drone.Delay <= 0.0f) {
                        float radius = commander ? 4.0f : 2.6f;
                        if (Vector3.DistanceSquared(drone.Target, player) < radius * radius) {
                            Armor = Math.Max(0, Armor - (commander ? 32 : 18) - 6 * Plan.Difficulty);
                        }

                        _explosions.Add(drone.Target);
                        drone.Delay = commander ? 3.0f : 4.8f;
                    }
                }

                _drones[i] = drone;
            }
        }
    }
}
