using System;
using System.Numerics;
using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// 敵ウェーブの開始時刻、出現順と進入口を管理する
    /// </summary>
    internal sealed class EnemyWaveModel {
        /// <summary>最終ウェーブの番号</summary>
        private const int FinalWave = 3;

        private readonly int _initialCount;
        private readonly int _sniperInterval;
        private readonly Vector3[] _approaches;
        private int _pendingEnemyCount;
        private float _spawnDelay;

        /// <summary>現在のウェーブ番号</summary>
        public int Wave { get; private set; }
        /// <summary>次のウェーブまでの秒数</summary>
        public float Countdown { get; private set; } = 1.5f;
        /// <summary>現在のウェーブで出現待ちの敵数</summary>
        public int PendingEnemyCount => _pendingEnemyCount;
        /// <summary>最終ウェーブか</summary>
        public bool IsFinalWave => Wave == FinalWave;

        /// <summary>
        /// 任務の設定から敵の出現順を準備する
        /// </summary>
        /// <param name="mission">敵編成を定義する任務</param>
        /// <param name="approaches">敵の進入口の座標一覧</param>
        public EnemyWaveModel(IBattleMissionMaster mission, Vector3[] approaches) {
            _initialCount = Math.Max(1, mission.InitialCount);
            _sniperInterval = Math.Max(2, mission.SniperInterval);
            if (approaches == null || approaches.Length == 0) {
                throw new ArgumentException("進入口が必要です", nameof(approaches));
            }
            _approaches = (Vector3[])approaches.Clone();
        }

        /// <summary>
        /// 波の編成から出現する機体の初期条件を決める
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <param name="relay">中継機の座標</param>
        public (DroneType Type, Vector3 Position, float Delay)? Tick(float seconds, Vector3 relay) {
            if (Countdown > 0.0f) {
                Countdown = Math.Max(0.0f, Countdown - seconds);
                if (Countdown > 0.0f) {
                    return null;
                }

                Wave++;
                _pendingEnemyCount = _initialCount + 4 * (Wave - 1);
                _spawnDelay = 0.0f;
            }

            _spawnDelay -= seconds;
            if (_pendingEnemyCount <= 0 || _spawnDelay > 0.0f) {
                return null;
            }

            var index = _initialCount + 4 * (Wave - 1) - _pendingEnemyCount;
            var lane = _approaches[index / 5 % _approaches.Length] - relay;
            var angle = MathF.Atan2(lane.X, lane.Z) + (index % 5 - 2) * 0.155f;
            var commander = Wave == FinalWave && index == 0;
            var sniper = (index + 1) % _sniperInterval == 0;
            var type = commander ? DroneType.Commander : sniper ? DroneType.Sniper : DroneType.Striker;
            var offset = new Vector3(MathF.Sin(angle), 0.0f, MathF.Cos(angle)) * (new Vector2(lane.X, lane.Z).Length() + index % 4 * 1.7f);
            offset.Y = commander ? 5.0f : sniper ? 4.0f : 1.8f + index % 3 * 0.55f;
            _pendingEnemyCount--;
            _spawnDelay += index % 5 == 4 ? 1.6f : 0.19f;
            return (type, relay + offset, 4.0f + index % 3);
        }

        /// <summary>
        /// 次のウェーブの待ち時間を開始する
        /// </summary>
        public void ScheduleNextWave() => Countdown = 3.5f;
    }
}
