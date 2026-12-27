using System.Linq;
using System.Numerics;
using NUnit.Framework;
using SampleGame.Battle.Domain;
using SampleGame.Core;

namespace SampleGame.Tests {
    /// <summary>
    /// 防衛戦の時間進行と武器判定をフレーム単位で検証する
    /// </summary>
    public sealed class DefenseModelTests {
        /// <summary>一回の経過時間</summary>
        private const float Step = 1.0f / 60.0f;

        /// <summary>
        /// 全兵科で初任務をクリアでき、決着後は戦果が増えない
        /// </summary>
        /// <param name="role">出撃する兵科</param>
        [TestCase(SortieRole.Ranger)]
        [TestCase(SortieRole.WingDiver)]
        [TestCase(SortieRole.AirRaider)]
        [TestCase(SortieRole.Fencer)]
        public void ClearAllWaves(SortieRole role) {
            var model = Create(role);
            var origin = new Vector3(1.0f, 2.0f, -4.0f);
            bool commanderSeen = false;
            for (int i = 0; i < 7200 && !model.Finished; i++) {
                var target = model.Drones.OrderBy(x => Vector3.DistanceSquared(x.Position, model.Relay)).FirstOrDefault();
                commanderSeen |= model.Drones.Any(x => x.Type == DroneType.Commander);
                var input = new DefenseInput(Vector3.Zero, origin, Vector3.Normalize(target.Position - origin), 80.0f, target.Id != 0, Vector3.Distance(target.Position, model.Relay) < 8.0f && target.Id != 0);
                model.Tick(Step, input);
            }

            Assert.IsTrue(commanderSeen);
            Assert.IsTrue(model.Won);
            Assert.AreEqual(3, model.Wave);
            Assert.AreEqual(0, model.Remaining);
            int score = model.Score;
            model.Tick(Step, new DefenseInput(Vector3.Zero, origin, Vector3.UnitZ, 80.0f, true, true));
            Assert.AreEqual(score, model.Score);
            Assert.IsFalse(model.Fired);
            Assert.IsFalse(model.Discharged);
            Assert.IsEmpty(model.Explosions);
        }

        /// <summary>
        /// 無操作で狙撃を受けると装甲を失い敗北する
        /// </summary>
        [Test]
        public void LoseArmor() {
            var model = Create(SortieRole.WingDiver);
            for (int i = 0; i < 3600 && !model.Finished; i++) {
                model.Tick(Step, default);
            }

            Assert.IsFalse(model.Won);
            Assert.AreEqual(0, model.Armor);
            Assert.Greater(model.Integrity, 0);
        }

        /// <summary>
        /// 狙撃を回避しても中継機が破壊されれば敗北する
        /// </summary>
        [Test]
        public void LoseRelay() {
            var model = new DefenseModel(new SortiePlan("mission_004", SortieRole.Fencer, 2), 20, 5, 1.0f, new Vector3(4.0f, 0.0f, -2.0f), CreateApproaches());
            for (int i = 0; i < 3600 && !model.Finished; i++) {
                var input = new DefenseInput(Vector3.UnitX * (i * 0.08f), Vector3.Zero, Vector3.UnitZ, 80.0f, false, false);
                model.Tick(Step, input);
            }

            Assert.IsFalse(model.Won);
            Assert.AreEqual(0, model.Integrity);
            Assert.AreEqual(model.Plan.Armor, model.Armor);
        }

        /// <summary>
        /// 最初の遮蔽物で射撃が止まり、その奥の機体に命中しない
        /// </summary>
        [Test]
        public void BlockShot() {
            var model = Create(SortieRole.Fencer);
            while (model.Drones.Count == 0 && model.Countdown > 0.0f) {
                model.Tick(Step, default);
            }

            var direction = Vector3.Normalize(model.Drones[0].Position);
            model.Tick(Step, new DefenseInput(Vector3.Zero, Vector3.Zero, direction, 2.0f, true, false));
            Assert.IsTrue(model.Fired);
            Assert.IsFalse(model.Hit);
            Assert.AreEqual(direction * 2.0f, model.Impact);
            Assert.AreEqual(0, model.Kills);
        }

        /// <summary>
        /// 空弾倉とパルスの待機時間が独立して進む
        /// </summary>
        [Test]
        public void ReloadAndRecharge() {
            var model = Create(SortieRole.Fencer);
            var input = new DefenseInput(Vector3.Zero, Vector3.Zero, Vector3.UnitY, 80.0f, true, true);
            model.Tick(Step, input);
            Assert.IsTrue(model.Discharged);
            for (int i = 0; i < 300 && model.Ammo > 0; i++) {
                model.Tick(Step, input);
                Assert.IsFalse(model.Discharged);
            }

            Assert.AreEqual(0, model.Ammo);
            Assert.Greater(model.Reload, 0.0f);
            model.Tick(Step, input);
            Assert.IsFalse(model.Fired);
            for (int i = 0; i < 110; i++) {
                model.Tick(Step, default);
            }

            Assert.AreEqual(model.Plan.Magazine, model.Ammo);
            Assert.Greater(model.Pulse, 0.0f);
            for (int i = 0; i < 300; i++) {
                model.Tick(Step, default);
            }

            model.Tick(Step, input);
            Assert.IsTrue(model.Discharged);
        }

        /// <summary>
        /// 射撃と同時に要求した手動装填は一度だけ開始し、装填中は射撃を抑止する
        /// </summary>
        [Test]
        public void ReloadPartialMagazine() {
            var model = Create(SortieRole.Ranger);
            var input = new DefenseInput(Vector3.Zero, Vector3.Zero, Vector3.UnitZ, 80.0f, true, false, true);
            model.Tick(Step, input);
            Assert.IsTrue(model.Fired);
            Assert.AreEqual(0.0f, model.Reload);
            model.Tick(Step, input);
            Assert.AreEqual(model.Plan.ReloadDuration, model.Reload);
            for (int i = 0; i < 95; i++) {
                model.Tick(Step, input);
                Assert.IsFalse(model.Fired);
            }

            Assert.AreEqual(model.Plan.Magazine - 1, model.Ammo);
            model.Tick(0.2f, default);
            Assert.AreEqual(model.Plan.Magazine, model.Ammo);
            Assert.AreEqual(0.0f, model.Reload);
        }

        /// <summary>
        /// ステージに配置した進入口を五機ごとに切り替える
        /// </summary>
        [Test]
        public void SpawnFromStageApproaches() {
            var relay = new Vector3(10.0f, 2.0f, -7.0f);
            var approaches = new[] { relay + Vector3.UnitZ * 30.0f, relay + Vector3.UnitX * 30.0f, relay - Vector3.UnitX * 30.0f };
            var model = new DefenseModel(new SortiePlan("mission_002", SortieRole.Ranger, 1), 12, 5, 4.0f, relay, approaches);
            for (int i = 0; i < 480 && model.Drones.Count < 11; i++) {
                model.Tick(Step, default);
            }

            Assert.AreEqual(11, model.Drones.Count);
            Assert.Greater(model.Drones[4].Position.Z, relay.Z + 10.0f);
            Assert.Greater(model.Drones[5].Position.X, relay.X + 10.0f);
            Assert.Greater(model.Drones[9].Position.X, relay.X + 10.0f);
            Assert.Less(model.Drones[10].Position.X, relay.X - 10.0f);
            Assert.Greater(model.Drones[10].Position.Y, relay.Y + 4.0f);
        }

        /// <summary>
        /// 正面と左右からの進入口を用意する
        /// </summary>
        private static Vector3[] CreateApproaches() => new[] { new Vector3(4, 0, 24), new Vector3(30, 0, 3), new Vector3(-22, 0, 2) };

        /// <summary>
        /// 初任務の標準難易度で防衛戦を作る
        /// </summary>
        /// <param name="role">出撃する兵科</param>
        private static DefenseModel Create(SortieRole role) =>
            new(new SortiePlan("mission_001", role, 1), 8, 5, 0.0f, new Vector3(4.0f, 0.0f, -2.0f), CreateApproaches());
    }
}
