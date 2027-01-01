using System;
using System.Collections.Generic;
using System.Numerics;
using GameFramework;
using SampleGame.Battle.Domain;
using SampleGame.Core;

namespace SampleGame.Battle.DomainService {
    /// <summary>
    /// Battle セッションで利用するモデルを保持する
    /// </summary>
    internal sealed class ModelStore : IDisposable {
        private readonly AutoIdModelStorage<EnemyModel> _enemyModelStorage = new();

        /// <summary>戦場に残る敵機</summary>
        public IReadOnlyList<EnemyModel> Enemies => _enemyModelStorage.Items;
        /// <summary>プレイヤーの主武器</summary>
        public WeaponModel Weapon { get; private set; }
        /// <summary>出撃先として確定したミッションのモデル</summary>
        public MissionModel Mission { get; private set; }
        /// <summary>生成が完了したステージのモデル</summary>
        public StageModel Stage { get; private set; }
        /// <summary>バトルに参加するプレイヤーのモデル</summary>
        public PlayerModel Player { get; private set; }
        /// <summary>防衛対象の中継機</summary>
        public RelayModel Relay { get; private set; }
        /// <summary>防衛戦の進行</summary>
        public BattleProgressModel BattleProgress { get; private set; }

        /// <inheritdoc/>
        public void Dispose() {
            ClearBattle();
            _enemyModelStorage.Dispose();
        }

        /// <summary>
        /// 個体 ID を発行して機体を作る
        /// </summary>
        public EnemyModel CreateEnemy() => _enemyModelStorage.Create<EnemyModel>();

        /// <summary>
        /// 出現中の機体を取得する
        /// </summary>
        /// <param name="id">個体 ID</param>
        public EnemyModel GetEnemy(int id) => _enemyModelStorage.Get(id);

        /// <summary>
        /// 退場した機体を削除する
        /// </summary>
        /// <param name="id">個体 ID</param>
        public void DeleteEnemy(int id) => _enemyModelStorage.Delete(id);

        /// <summary>
        /// 開始するバトルのミッション、ステージ、プレイヤーのモデルを生成して保持する
        /// </summary>
        /// <param name="mission">確定したミッションのマスター</param>
        /// <param name="stage">生成が完了したステージのマスター</param>
        /// <param name="player">バトルに参加するプレイヤーのマスター</param>
        public void CreateBattle(IBattleMissionMaster mission, IBattleStageMaster stage, IBattlePlayerMaster player) {
            (Mission, Stage, Player) = (new MissionModel(mission), new StageModel(stage), new PlayerModel(player));
        }

        /// <summary>
        /// 読み込み済みの任務に対応する防衛戦を生成する
        /// </summary>
        /// <param name="plan">出撃条件</param>
        /// <param name="roster">装備と敵編成</param>
        /// <param name="relay">防衛地点</param>
        /// <param name="approaches">敵の進入口の座標一覧</param>
        public void CreateBattleProgress(SortiePlan plan, BattleRoster roster, Vector3 relay, Vector3[] approaches) {
            _enemyModelStorage.Clear();
            Weapon = roster.Weapon is IBattleLaserMaster laser && roster.Laser is { } spec
                ? new LaserModel(laser, spec)
                : new MachineGunModel((IBattleMachineGunMaster)roster.Weapon);
            Player.RestoreArmor(roster.Loadout.Armor, roster.Loadout.Armor);
            Relay = new RelayModel(relay);
            BattleProgress = new BattleProgressModel(plan, roster, Mission.Master, Player, Weapon, Enemies, Relay, approaches);
        }

        /// <summary>
        /// 保持しているバトルのモデルを解放する
        /// </summary>
        public void ClearBattle() {
            _enemyModelStorage.Clear();
            (Mission, Stage, Player, Weapon, Relay, BattleProgress) = (null, null, null, null, null, null);
        }
    }
}
