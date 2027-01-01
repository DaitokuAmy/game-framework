using System.Linq;
using System.Numerics;
using NUnit.Framework;
using SampleGame.Battle.DomainService;
using SampleGame.Core;
using SampleGame.Game.Infrastructure;
using SampleGame.Infrastructure;
using UnityEditor;

namespace SampleGame.Tests {
    /// <summary>
    /// 防衛戦の時間進行と武器判定をフレーム単位で検証する
    /// </summary>
    public sealed class BattleProgressModelTests {
        /// <summary>一回の経過時間</summary>
        private const float Step = 1.0f / 60.0f;

        private ModelStore _store;

        /// <summary>
        /// 各戦闘の個体登録を解除する
        /// </summary>
        [TearDown]
        public void TearDown() => _store?.Dispose();

        /// <summary>
        /// 武器入力は一度だけ消費し、移動入力は解除まで保持する
        /// </summary>
        [Test]
        public void ConsumeWeaponInputOnceAndKeepMovement() {
            var service = Create(SortieRole.Ranger);
            var battle = new BattleDomainService(_store);
            battle.SetPlayerMoveInput(Vector2.UnitX);
            service.SetWeaponInput(new WeaponInput(true, true));
            service.Tick(Step, Vector3.Zero);
            Assert.That(service.State.Fired && service.State.Discharged, Is.True);
            var ammo = service.State.Ammo;
            service.Tick(0.5f, Vector3.Zero);
            Assert.That(service.State.Ammo, Is.EqualTo(ammo));
            Assert.That(battle.PlayerMoveInput, Is.EqualTo(Vector2.UnitX));
            battle.SetPlayerMoveInput(Vector2.Zero);
            Assert.That(battle.PlayerMoveInput, Is.EqualTo(Vector2.Zero));
        }

        /// <summary>
        /// 全兵科で初任務をクリアでき、決着後は戦果が増えない
        /// </summary>
        /// <param name="role">出撃する兵科</param>
        [TestCase(SortieRole.Ranger)]
        [TestCase(SortieRole.WingDiver)]
        [TestCase(SortieRole.AirRaider)]
        [TestCase(SortieRole.Fencer)]
        public void ClearAllWaves(SortieRole role) {
            var service = Create(role);
            var commanderSeen = false;
            for (var i = 0; i < 7200 && !service.State.Finished; i++) {
                var target = service.State.Enemies.OrderBy(x => Vector3.DistanceSquared(x.Position, service.State.Relay)).FirstOrDefault();
                commanderSeen |= service.State.Enemies.Any(x => x.Type == DroneType.Commander);
                var input = new WeaponInput(target != null && !service.State.RequiresRelease,
                    target != null && Vector3.Distance(target.Position, service.State.Relay) < 8.0f);
                service.SetWeaponInput(input);
                service.Tick(Step, Vector3.Zero, target?.Id);
                // Gateway の代わりに着弾した機体と範囲内の機体を通知する。
                if (service.State.Fired && target != null) {
                    var radius = service.State.Roster.Weapon.BlastRadius;
                    if (radius > 0.0f) {
                        service.RecordBlast(target.Position);
                        NotifyArea(service, target.Position, radius, false);
                    }
                    else {
                        service.RecordHit(target.Id, false);
                    }
                }

                if (service.State.Discharged) {
                    NotifyArea(service, Vector3.Zero, service.State.PulseRadius, true);
                }
            }

            Assert.IsTrue(commanderSeen);
            Assert.IsTrue(service.State.Won);
            Assert.AreEqual(3, service.State.Wave);
            Assert.AreEqual(0, service.State.Remaining);
            var score = service.State.Score;
            service.SetWeaponInput(new WeaponInput(true, true));
            service.Tick(Step, Vector3.Zero);
            Assert.AreEqual(score, service.State.Score);
            Assert.IsFalse(service.State.Fired);
            Assert.IsFalse(service.State.Discharged);
            Assert.IsEmpty(service.State.Explosions);
        }

        /// <summary>
        /// 空中の回避と連打を拒否し、回避中だけジャンプと武器入力を止める
        /// </summary>
        [Test]
        public void DodgeRollRequiresGroundAndRecovery() {
            var service = Create(SortieRole.Ranger);
            var player = _store.Player;
            Assert.IsFalse(player.TryStartDodgeRoll());
            player.ObserveGround(true, false);
            Assert.IsTrue(player.TryStartDodgeRoll());
            Assert.IsFalse(player.TryStartJump());
            Assert.IsFalse(player.IsEvading);
            var input = new WeaponInput(true, true);
            service.SetWeaponInput(input);
            service.Tick(0.2f, Vector3.Zero);
            Assert.IsTrue(player.IsEvading);
            Assert.IsFalse(service.State.Fired);
            Assert.IsFalse(service.State.Discharged);
            service.SetWeaponInput(input);
            service.Tick(0.4f, Vector3.Zero);
            Assert.IsFalse(player.IsEvading);
            Assert.IsTrue(player.IsDodging);
            service.SetWeaponInput(input);
            service.Tick(0.3f, Vector3.Zero);
            Assert.IsFalse(player.IsDodging);
            Assert.IsTrue(service.State.Fired);
            Assert.IsFalse(player.TryStartDodgeRoll());
            service.Tick(0.4f, default);
            Assert.IsTrue(player.TryStartDodgeRoll());
        }

        /// <summary>
        /// 回避中に装填を進め、終了しても押下済みのパルスは発動しない
        /// </summary>
        [Test]
        public void DodgeRollPreservesReload() {
            var service = Create(SortieRole.Ranger);
            service.SetWeaponInput(new WeaponInput(true, false));
            service.Tick(Step, Vector3.Zero);
            service.SetWeaponInput(new WeaponInput(false, false, true));
            service.Tick(Step, Vector3.Zero);
            var reload = service.State.Reload;
            _store.Player.ObserveGround(true, false);
            Assert.IsTrue(_store.Player.TryStartDodgeRoll());
            service.SetWeaponInput(new WeaponInput(false, true));
            service.Tick(0.25f, Vector3.Zero);
            Assert.AreEqual(reload - 0.25f, service.State.Reload, 0.001f);
            service.Tick(0.65f, default);
            Assert.IsFalse(service.State.IsDodging);
            Assert.AreEqual(0.0f, service.State.Pulse);
            service.Tick(reload, default);
            Assert.AreEqual(service.State.Roster.Weapon.Magazine, service.State.Ammo);
        }

        /// <summary>
        /// 無操作で狙撃を受けると装甲を失い敗北する
        /// </summary>
        [Test]
        public void LoseArmor() {
            var service = Create(SortieRole.WingDiver);
            for (var i = 0; i < 3600 && !service.State.Finished; i++) {
                service.Tick(Step, default);
            }

            Assert.IsFalse(service.State.Won);
            Assert.AreEqual(0, service.State.Armor);
            Assert.Greater(service.State.Integrity, 0);
        }

        /// <summary>
        /// 狙撃を回避しても中継機が破壊されれば敗北する
        /// </summary>
        [Test]
        public void LoseRelay() {
            var service = Create("mission_004", SortieRole.Fencer, 2, new Vector3(4.0f, 0.0f, -2.0f), CreateApproaches());
            for (var i = 0; i < 3600 && !service.State.Finished; i++) {
                service.Tick(Step, Vector3.UnitX * (i * 0.08f));
            }

            Assert.IsFalse(service.State.Won);
            Assert.AreEqual(0, service.State.Integrity);
            Assert.AreEqual(service.State.Roster.Loadout.Armor, service.State.Armor);
        }

        /// <summary>
        /// 接触通知が届かない限り射撃してもダメージを与えない
        /// </summary>
        [Test]
        public void FireWithoutContact() {
            var service = Create(SortieRole.Fencer);
            while (service.State.Enemies.Count == 0 && service.State.Countdown > 0.0f) {
                service.Tick(Step, default);
            }

            service.SetWeaponInput(new WeaponInput(true, false));
            service.Tick(Step, Vector3.Zero);
            Assert.IsTrue(service.State.Fired);
            Assert.IsFalse(service.State.Hit);
            Assert.AreEqual(0, service.State.Kills);
        }

        /// <summary>
        /// 登録した個体の ID で被弾と体力を管理し、戦闘終了時に全個体を解放する
        /// </summary>
        [Test]
        public void TrackEnemyHealthById() {
            var service = Create(SortieRole.Ranger);
            for (var i = 0; i < 300 && service.State.Enemies.Count < 2; i++) {
                service.Tick(Step, default);
            }

            Assert.AreEqual(2, _store.Enemies.Count);
            var first = service.State.Enemies[0];
            var second = service.State.Enemies[1];
            Assert.AreSame(first, _store.GetEnemy(first.Id));
            Assert.AreNotEqual(first.Id, second.Id);
            service.RecordHit(first.Id, false);
            service.Tick(Step, default);
            Assert.AreEqual(first.MaxHealth - service.State.Roster.Weapon.Power, first.Health);
            Assert.IsTrue(first.IsFlashing);
            Assert.AreEqual(second.MaxHealth, second.Health);
            _store.ClearBattle();
            Assert.IsEmpty(_store.Enemies);
        }

        /// <summary>
        /// 同じ機体への複数の通知と退場後の通知で撃破数が増えない
        /// </summary>
        [Test]
        public void ApplyHitOncePerEnemy() {
            var service = Create(SortieRole.Fencer);
            while (service.State.Enemies.Count == 0 && service.State.Countdown > 0.0f) {
                service.Tick(Step, default);
            }

            var id = service.State.Enemies[0].Id;
            service.RecordHit(id, false);
            service.RecordHit(id, false);
            Assert.AreEqual(0, service.State.Kills);
            service.Tick(Step, default);
            Assert.IsTrue(service.State.Hit);
            CollectionAssert.AreEqual(new[] { id }, service.State.RemovedEnemyIds);
            Assert.IsNull(_store.GetEnemy(id));
            service.RecordHit(id, false);
            service.Tick(Step, default);
            Assert.IsFalse(service.State.Hit);
            Assert.IsEmpty(service.State.RemovedEnemyIds);
            Assert.AreEqual(1, service.State.Kills);
        }

        /// <summary>
        /// 空弾倉とパルスの待機時間が独立して進む
        /// </summary>
        [Test]
        public void ReloadAndRecharge() {
            var service = Create(SortieRole.Fencer);
            var input = new WeaponInput(true, true);
            service.SetWeaponInput(input);
            service.Tick(Step, Vector3.Zero);
            Assert.IsTrue(service.State.Discharged);
            for (var i = 0; i < 300 && service.State.Ammo > 0; i++) {
                service.SetWeaponInput(input);
                service.Tick(Step, Vector3.Zero);
                Assert.IsFalse(service.State.Discharged);
            }

            Assert.AreEqual(0, service.State.Ammo);
            Assert.Greater(service.State.Reload, 0.0f);
            service.SetWeaponInput(input);
            service.Tick(Step, Vector3.Zero);
            Assert.IsFalse(service.State.Fired);
            for (var i = 0; i < 110; i++) {
                service.Tick(Step, default);
            }

            Assert.AreEqual(service.State.Roster.Weapon.Magazine, service.State.Ammo);
            Assert.Greater(service.State.Pulse, 0.0f);
            for (var i = 0; i < 300; i++) {
                service.Tick(Step, default);
            }

            service.SetWeaponInput(input);
            service.Tick(Step, Vector3.Zero);
            Assert.IsTrue(service.State.Discharged);
        }

        /// <summary>
        /// 射撃と同時に要求した手動装填は一度だけ開始し、装填中は射撃を抑止する
        /// </summary>
        [Test]
        public void ReloadPartialMagazine() {
            var service = Create(SortieRole.Ranger);
            var input = new WeaponInput(true, false, true);
            service.SetWeaponInput(input);
            service.Tick(Step, Vector3.Zero);
            Assert.IsTrue(service.State.Fired);
            Assert.AreEqual(0.0f, service.State.Reload);
            service.SetWeaponInput(input);
            service.Tick(Step, Vector3.Zero);
            Assert.AreEqual(service.State.Roster.Weapon.ReloadDuration, service.State.Reload);
            for (var i = 0; i < 95; i++) {
                service.SetWeaponInput(input);
                service.Tick(Step, Vector3.Zero);
                Assert.IsFalse(service.State.Fired);
            }

            Assert.AreEqual(service.State.Roster.Weapon.Magazine - 1, service.State.Ammo);
            service.Tick(0.2f, default);
            Assert.AreEqual(service.State.Roster.Weapon.Magazine, service.State.Ammo);
            Assert.AreEqual(0.0f, service.State.Reload);
        }

        /// <summary>
        /// ステージに配置した進入口を五機ごとに切り替える
        /// </summary>
        [Test]
        public void SpawnFromStageApproaches() {
            var relay = new Vector3(10.0f, 2.0f, -7.0f);
            var approaches = new[] { relay + Vector3.UnitZ * 30.0f, relay + Vector3.UnitX * 30.0f, relay - Vector3.UnitX * 30.0f };
            var service = Create("mission_002", SortieRole.Ranger, 1, relay, approaches);
            for (var i = 0; i < 480 && service.State.Enemies.Count < 11; i++) {
                service.Tick(Step, default);
            }

            Assert.AreEqual(11, service.State.Enemies.Count);
            Assert.Greater(service.State.Enemies[4].Position.Z, relay.Z + 10.0f);
            Assert.Greater(service.State.Enemies[5].Position.X, relay.X + 10.0f);
            Assert.Greater(service.State.Enemies[9].Position.X, relay.X + 10.0f);
            Assert.Less(service.State.Enemies[10].Position.X, relay.X - 10.0f);
            Assert.Greater(service.State.Enemies[10].Position.Y, relay.Y + 4.0f);
        }

        /// <summary>
        /// テスト用に範囲内の個体を通知する
        /// </summary>
        /// <param name="service">防衛戦</param>
        /// <param name="center">中心</param>
        /// <param name="radius">半径</param>
        /// <param name="pulse">パルスによる接触か</param>
        private static void NotifyArea(BattleProgressDomainService service, Vector3 center, float radius, bool pulse) {
            foreach (var drone in service.State.Enemies) {
                if (Vector3.Distance(center, drone.Position) <= radius) {
                    service.RecordHit(drone.Id, pulse);
                }
            }
        }

        /// <summary>
        /// 正面と左右からの進入口を用意する
        /// </summary>
        private static Vector3[] CreateApproaches() => new[] { new Vector3(4, 0, 24), new Vector3(30, 0, 3), new Vector3(-22, 0, 2) };

        /// <summary>
        /// 初任務の標準難易度で防衛戦を作る
        /// </summary>
        /// <param name="role">出撃する兵科</param>
        private BattleProgressDomainService Create(SortieRole role) =>
            Create("mission_001", role, 1, new Vector3(4.0f, 0.0f, -2.0f), CreateApproaches());

        /// <summary>
        /// 実際のテーブルを参照して検証用の防衛戦を作る
        /// </summary>
        /// <param name="missionId">ミッション ID</param>
        /// <param name="role">兵科</param>
        /// <param name="difficulty">難易度</param>
        /// <param name="relay">防衛地点</param>
        /// <param name="approaches">進入口の座標一覧</param>
        private BattleProgressDomainService Create(string missionId, SortieRole role, int difficulty, Vector3 relay, Vector3[] approaches) {
            const string directory = "Assets/SampleGame/Gameplay/Table/";
            var mission = (IBattleMissionMaster)AssetDatabase.LoadAssetAtPath<BattleMissionTableData>(directory + "dat_gameplay_battle_mission_table.gftable").FindById(missionId);
            var loadout = AssetDatabase.LoadAssetAtPath<BattleLoadoutTableData>(directory + "dat_gameplay_battle_loadout_table.gftable").FindByRole(role);
            var guns = AssetDatabase.LoadAssetAtPath<BattleMachineGunTableData>(directory + "dat_gameplay_battle_machine_gun_table.gftable");
            var enemyTable = AssetDatabase.LoadAssetAtPath<BattleEnemyTableData>(directory + "dat_gameplay_battle_enemy_table.gftable");
            var lasers = AssetDatabase.LoadAssetAtPath<BattleLaserTableData>(directory + "dat_gameplay_battle_laser_table.gftable");
            var catalog = guns.Records.Concat<IBattleWeaponMaster>(lasers.Records).CreateCatalog();
            var weapon = catalog.Weapons.Single(item => item.RoleId == loadout.Id);
            var roster = new BattleRoster(loadout, weapon, enemyTable.FindById(mission.StrikerBattleEnemyId),
                enemyTable.FindById(mission.SniperBattleEnemyId), enemyTable.FindById(mission.CommanderBattleEnemyId), weapon.Laser);
            _store = new ModelStore();
            _store.CreateBattle(mission, null, null);
            var service = new BattleProgressDomainService(_store);
            service.Start(new SortiePlan(missionId, loadout.Id, difficulty), roster, relay, approaches);
            return service;
        }
    }
}
