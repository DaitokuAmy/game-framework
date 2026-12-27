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

        private readonly Queue<(int EnemyId, bool Pulse)> _pendingHits = new();
        private readonly List<Vector3> _pendingBlastCenters = new();
        private readonly List<int> _removedEnemyIds = new();
        private readonly PlayerModel _player;
        private readonly WeaponModel _weapon;
        private readonly RelayModel _relay;
        private readonly List<Vector3> _explosions = new();
        private readonly int _initialCount;
        private readonly int _sniperInterval;
        private readonly float _approachHeight;
        private readonly Vector3[] _approaches;

        private int _pending;
        private int _points;
        private float _spawnDelay;

        /// <summary>決着後に経過した秒数</summary>
        public float ResultElapsed { get; private set; }
        /// <inheritdoc/>
        public SortiePlan Plan { get; }
        /// <inheritdoc/>
        public DefenseRoster Roster { get; }
        /// <inheritdoc/>
        public Vector3 Relay => _relay.Position;
        /// <inheritdoc/>
        public int Wave { get; private set; }
        /// <inheritdoc/>
        public int Remaining => _pending + Enemies.Count;
        /// <inheritdoc/>
        public float Countdown { get; private set; }
        /// <inheritdoc/>
        public int Integrity => _relay.Integrity;
        /// <inheritdoc/>
        public int Armor => _player.Armor;
        /// <inheritdoc/>
        public bool IsDodging => _player.IsDodging;
        /// <inheritdoc/>
        public int Ammo => _weapon.Ammo;
        /// <inheritdoc/>
        public float Reload => _weapon.Reload;
        /// <inheritdoc/>
        public float Pulse => _weapon.Pulse;
        /// <inheritdoc/>
        public float PulseRadius => _weapon.PulseRadius;
        /// <inheritdoc/>
        public int Kills { get; private set; }
        /// <inheritdoc/>
        public int Score => _points + (Won ? (Integrity + Armor) * (Plan.Difficulty + 1) * 5 : 0);
        /// <inheritdoc/>
        public bool Finished => Integrity <= 0 || Armor <= 0 || Won;
        /// <inheritdoc/>
        public bool Won => Wave == FinalWave && Remaining == 0 && Armor > 0 && Integrity > 0;
        /// <inheritdoc/>
        public bool Fired => _weapon.Fired;
        /// <inheritdoc/>
        public bool Hit { get; private set; }
        /// <inheritdoc/>
        public bool Discharged => _weapon.Discharged;
        /// <inheritdoc/>
        public IReadOnlyList<int> RemovedEnemyIds => _removedEnemyIds;
        /// <inheritdoc/>
        public IReadOnlyList<IEnemyState> Enemies { get; }
        /// <inheritdoc/>
        public IReadOnlyList<Vector3> Explosions => _explosions;

        /// <summary>
        /// ステージから中継機と進入口の位置を受け取り、第一波を待機させる
        /// </summary>
        /// <param name="plan">出撃条件</param>
        /// <param name="roster">装備と敵編成</param>
        /// <param name="mission">敵編成を定義する任務</param>
        /// <param name="player">防衛するプレイヤー</param>
        /// <param name="weapon">装備した主武器</param>
        /// <param name="enemies">出現中の敵機</param>
        /// <param name="relay">防衛対象の中継機</param>
        /// <param name="approaches">敵の進入口の座標一覧</param>
        public DefenseModel(SortiePlan plan, DefenseRoster roster, IBattleMissionMaster mission, PlayerModel player, WeaponModel weapon, IReadOnlyList<IEnemyState> enemies, RelayModel relay, Vector3[] approaches) {
            Plan = plan;
            Roster = roster;
            _player = player;
            _weapon = weapon;
            Enemies = enemies;
            _approachHeight = mission.ApproachHeight;
            _initialCount = Math.Max(1, mission.InitialCount);
            _sniperInterval = Math.Max(2, mission.SniperInterval);
            if (approaches == null || approaches.Length == 0) {
                throw new ArgumentException("進入口が必要です", nameof(approaches));
            }

            _approaches = (Vector3[])approaches.Clone();
            _relay = relay;
            Countdown = 1.5f;
        }

        /// <summary>
        /// 次の戦闘更新で処理する接触を記録する
        /// </summary>
        /// <param name="enemyId">接触した個体 ID</param>
        /// <param name="pulse">パルスによる接触か</param>
        public void RecordHit(int enemyId, bool pulse) => _pendingHits.Enqueue((enemyId, pulse));

        /// <summary>
        /// 接触を検出した順に一件取り出す
        /// </summary>
        /// <param name="hit">接触した個体 ID とパルスの判別</param>
        public bool TryDequeueHit(out (int EnemyId, bool Pulse) hit) => _pendingHits.TryDequeue(out hit);

        /// <summary>
        /// 更新中の通知を初期化する
        /// </summary>
        public void BeginTick() {
            Hit = false;
            _explosions.Clear();
            _explosions.AddRange(_pendingBlastCenters);
            _pendingBlastCenters.Clear();
            _removedEnemyIds.Clear();
        }

        /// <summary>
        /// 波の編成から出現する機体の初期条件を決める
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        public (DroneType Type, Vector3 Position, float Delay)? TickWave(float seconds) {
            if (Countdown > 0.0f) {
                Countdown = Math.Max(0.0f, Countdown - seconds);
                if (Countdown > 0.0f) {
                    return null;
                }

                Wave++;
                _pending = _initialCount + 4 * (Wave - 1);
                _spawnDelay = 0.0f;
            }

            _spawnDelay -= seconds;
            if (_pending <= 0 || _spawnDelay > 0.0f) {
                return null;
            }

            var index = _initialCount + 4 * (Wave - 1) - _pending;
            var lane = _approaches[index / 5 % _approaches.Length] - Relay;
            var angle = MathF.Atan2(lane.X, lane.Z) + (index % 5 - 2) * 0.155f;
            var commander = Wave == FinalWave && index == 0;
            var sniper = (index + 1) % _sniperInterval == 0;
            var type = commander ? DroneType.Commander : sniper ? DroneType.Sniper : DroneType.Striker;
            var offset = new Vector3(MathF.Sin(angle), 0.0f, MathF.Cos(angle)) * (new Vector2(lane.X, lane.Z).Length() + index % 4 * 1.7f);
            offset.Y = commander ? 5.0f : sniper ? 4.0f : 1.8f + index % 3 * 0.55f;
            _pending--;
            _spawnDelay += index % 5 == 4 ? 1.6f : 0.19f;
            return (type, Relay + offset, 4.0f + index % 3);
        }

        /// <summary>
        /// 撃破した機体の得点と退場を記録する
        /// </summary>
        /// <param name="enemy">被弾した機体</param>
        /// <param name="pulse">パルスによる接触か</param>
        public void ResolveHit(EnemyModel enemy, bool pulse) {
            Hit |= !pulse;
            enemy.TakeDamage(pulse ? 130 : Roster.Weapon.Power);
            if (!enemy.IsDestroyed) {
                return;
            }

            Kills++;
            _points += (Plan.Difficulty + 1) * enemy.Master.Score;
            _explosions.Add(enemy.Position);
            _removedEnemyIds.Add(enemy.Id);
        }

        /// <summary>
        /// 爆風演出を記録する
        /// </summary>
        /// <param name="point">着弾地点</param>
        public void RecordBlast(Vector3 point) => _pendingBlastCenters.Add(point);

        /// <summary>
        /// 防衛地点とプレイヤーに対する攻撃を解決する
        /// </summary>
        /// <param name="enemy">攻撃を行う機体</param>
        /// <param name="seconds">経過秒数</param>
        /// <param name="player">プレイヤーの足元</param>
        /// <returns>中継機への突入で退場したか</returns>
        public bool AdvanceEnemy(EnemyModel enemy, float seconds, Vector3 player) {
            var speed = 2.1f + Wave * 0.22f + Plan.Difficulty * 0.42f;
            if (enemy.Tick(seconds, Relay, player, speed, _approachHeight) is not Vector3 point) {
                return false;
            }

            _explosions.Add(point);
            if (enemy.Type == DroneType.Striker) {
                _relay.Damage(10 + Plan.Difficulty * 3);
                _removedEnemyIds.Add(enemy.Id);
                return true;
            }

            if (!_player.IsEvading && Vector3.DistanceSquared(point, player) < enemy.BlastRadius * enemy.BlastRadius) {
                _player.TakeDamage((enemy.Type == DroneType.Commander ? 32 : 18) + 6 * Plan.Difficulty);
            }
            return false;
        }

        /// <summary>
        /// 決着後の経過時間を進める
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        public void TickResult(float seconds) {
            if (Finished && seconds > 0.0f) {
                ResultElapsed += seconds;
            }
        }

        /// <summary>
        /// 波の終了時に次の波へ向けて補給する
        /// </summary>
        public void EndTick() {
            if (!Finished && Countdown <= 0.0f && Remaining == 0) {
                Countdown = 3.5f;
                _player.RestoreArmor(25, Roster.Loadout.Armor);
                _relay.Repair(12);
                _weapon.Refill();
            }
        }
    }
}
