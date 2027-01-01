using System;
using System.Numerics;
using GameFramework;
using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// 一機の耐久値、飛行と攻撃予告を管理する
    /// </summary>
    public sealed class EnemyModel : IIdModel<int>, IEnemyState {
        private const float WarningDuration = 1.6f;

        private float _flashTime;
        private float _delay;
        private float _elapsed;

        /// <inheritdoc/>
        public int Id { get; private set; }
        /// <inheritdoc/>
        public DroneType Type { get; private set; }
        /// <inheritdoc/>
        public Vector3 Position { get; private set; }
        /// <inheritdoc/>
        public Vector3 Target { get; private set; }
        /// <inheritdoc/>
        public int Health { get; private set; }
        /// <inheritdoc/>
        public int MaxHealth { get; private set; }
        /// <inheritdoc/>
        public bool IsFlashing => _flashTime > 0.0f;
        /// <inheritdoc/>
        public float WarningRatio => Type != DroneType.Striker && _delay <= WarningDuration ? _delay / WarningDuration : 0.0f;
        /// <inheritdoc/>
        public float BlastRadius => Type == DroneType.Commander ? 4.0f : 2.6f;
        /// <summary>耐久値が尽きたか</summary>
        public bool IsDestroyed => Health == 0;
        /// <summary>出現時に割り当てた機種の定義</summary>
        public IBattleEnemyMaster Master { get; private set; }

        /// <summary>
        /// 機種と出現条件に応じて初期化する
        /// </summary>
        /// <param name="master">機種の定義</param>
        /// <param name="type">任務での役割</param>
        /// <param name="difficulty">難易度</param>
        /// <param name="position">出現位置</param>
        /// <param name="delay">最初の攻撃までの秒数</param>
        public void Setup(IBattleEnemyMaster master, DroneType type, int difficulty, Vector3 position, float delay) {
            Master = master;
            Type = type;
            MaxHealth = Math.Max(1, (int)(master.Health * (0.78f + 0.21f * difficulty)));
            Health = MaxHealth;
            Position = position;
            Target = default;
            _delay = delay;
            _flashTime = 0.0f;
            _elapsed = 0.0f;
        }

        /// <summary>
        /// 機体の耐久値を消費し、被弾表示を開始する
        /// </summary>
        /// <param name="power">攻撃の威力</param>
        public void TakeDamage(int power) {
            if (power <= 0 || IsDestroyed) {
                return;
            }

            Health = Math.Max(0, Health - power);
            _flashTime = 0.1f;
        }

        /// <summary>
        /// 機体を進め、攻撃が成立したフレームに突入先または爆撃地点を返す
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <param name="relay">防衛地点</param>
        /// <param name="player">プレイヤーの位置</param>
        /// <param name="speed">接近速度</param>
        /// <param name="height">進入高度の補正</param>
        /// <returns>攻撃地点。攻撃しなかった場合は null</returns>
        public Vector3? Tick(float seconds, Vector3 relay, Vector3 player, float speed, float height) {
            if (IsDestroyed || seconds <= 0.0f) {
                return null;
            }

            _elapsed += seconds;
            _flashTime = Math.Max(0.0f, _flashTime - seconds);
            var striker = Type == DroneType.Striker;
            var commander = Type == DroneType.Commander;
            var inward = relay - Position;
            inward.Y = 0.0f;
            var distance = inward.Length();
            var position = Position;
            if (distance > (striker ? 1.4f : 12.0f)) {
                position += inward / distance * (speed * seconds);
            }
            else if (striker) {
                return Position;
            }
            else {
                position += Vector3.Cross(Vector3.UnitY, inward) * (seconds * 0.19f);
            }

            var clearance = Math.Min(height, distance * 0.22f);
            var phase = _elapsed * 2.4f + Id * 3.7f;
            position.Y = relay.Y + clearance + (striker ? 1.5f + distance * 0.03f : commander ? 4.5f : 3.3f) + MathF.Sin(phase) * 0.42f;
            Position = position;
            if (striker) {
                return null;
            }

            var previous = _delay;
            _delay -= seconds;
            if (previous > WarningDuration && _delay <= WarningDuration) {
                Target = player;
            }

            if (_delay > 0.0f) {
                return null;
            }

            _delay = commander ? 3.0f : 4.8f;
            return Target;
        }

        /// <inheritdoc/>
        void IIdModel<int>.SetId(int id) => Id = id;
    }
}
