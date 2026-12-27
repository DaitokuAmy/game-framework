using System.Numerics;
using SampleGame.Core;

namespace SampleGame.Battle.DomainService {
    /// <summary>
    /// 出撃から決着までの防衛戦を操作する
    /// </summary>
    public sealed class DefenseDomainService {
        private readonly ModelStore _modelStore;

        /// <summary>最新の防衛状況</summary>
        public IDefenseState State => _modelStore.Defense;
        /// <summary>決着後に経過した秒数</summary>
        public float ResultElapsed => _modelStore.Defense.ResultElapsed;

        /// <summary>
        /// セッションと同じ寿命のモデルストアを受け取る
        /// </summary>
        /// <param name="modelStore">バトルのモデルストア</param>
        internal DefenseDomainService(ModelStore modelStore) => _modelStore = modelStore;

        /// <summary>
        /// 選択した任務と装備で防衛戦を開始する
        /// </summary>
        /// <param name="plan">出撃条件</param>
        /// <param name="roster">装備と敵編成</param>
        /// <param name="relay">防衛地点</param>
        /// <param name="approaches">敵の進入口の座標一覧</param>
        public void Start(SortiePlan plan, DefenseRoster roster, Vector3 relay, Vector3[] approaches) {
            _modelStore.CreateDefense(plan, roster, relay, approaches);
        }

        /// <summary>
        /// 次の戦闘更新に対する武器入力を設定する
        /// </summary>
        /// <param name="input">射撃と装填の要求</param>
        public void SetWeaponInput(WeaponInput input) => _modelStore.Weapon?.SetInput(input);

        /// <summary>
        /// 決着後の時間を進める
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        public void TickResult(float seconds) => _modelStore.Defense.TickResult(seconds);

        /// <summary>
        /// 観測した位置と射撃要求を防衛戦に反映する
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <param name="playerPosition">プレイヤーの現在位置</param>
        public void Tick(float seconds, Vector3 playerPosition) {
            var defense = _modelStore.Defense;
            defense.BeginTick();
            if (defense.Finished || seconds <= 0.0f) {
                _modelStore.Weapon.Tick(0.0f, false);
                return;
            }

            ResolveHits();
            if (defense.TickWave(seconds) is { } spawn) {
                var enemy = _modelStore.CreateEnemy();
                enemy.Setup(defense.Roster.GetEnemy(spawn.Type), spawn.Type, defense.Plan.Difficulty, spawn.Position, spawn.Delay);
            }

            _modelStore.Player.TickDodgeRoll(seconds);
            // 回避中も装填と再使用待ちは進め、新しい武器操作は受け付けない。
            _modelStore.Weapon.Tick(defense.Finished ? 0.0f : seconds, !_modelStore.Player.IsDodging);
            for (var i = _modelStore.Enemies.Count - 1; i >= 0 && !defense.Finished; i--) {
                var enemy = _modelStore.Enemies[i];
                if (defense.AdvanceEnemy(enemy, seconds, playerPosition)) {
                    _modelStore.DeleteEnemy(enemy.Id);
                }
            }

            if (playerPosition.Y < -4.0f) {
                _modelStore.Player.TakeDamage(_modelStore.Player.Armor);
            }
            defense.EndTick();
        }

        /// <summary>
        /// 次の戦闘更新で処理する接触を記録する
        /// </summary>
        /// <param name="enemyId">接触した個体 ID</param>
        /// <param name="pulse">パルスによる接触か</param>
        public void RecordHit(int enemyId, bool pulse) => _modelStore.Defense?.RecordHit(enemyId, pulse);

        /// <summary>
        /// 爆発する弾の着弾地点を記録する
        /// </summary>
        /// <param name="point">着弾地点</param>
        public void RecordBlast(Vector3 point) => _modelStore.Defense?.RecordBlast(point);

        /// <summary>
        /// 接触を個体 ID で解決し、撃破した機体は後続の判定から除外する
        /// </summary>
        private void ResolveHits() {
            while (_modelStore.Defense.TryDequeueHit(out var hit)) {
                var enemy = _modelStore.GetEnemy(hit.EnemyId);
                if (enemy == null) {
                    continue;
                }

                _modelStore.Defense.ResolveHit(enemy, hit.Pulse);
                if (enemy.IsDestroyed) {
                    _modelStore.DeleteEnemy(enemy.Id);
                }
            }
        }
    }
}
