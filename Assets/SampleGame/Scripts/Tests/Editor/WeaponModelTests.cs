using System;
using System.Collections.Generic;
using NUnit.Framework;
using SampleGame.Battle.Domain;
using SampleGame.Core;
using SampleGame.Infrastructure;

namespace SampleGame.Tests {
    /// <summary>
    /// 連続照射と装填の境界を検証する
    /// </summary>
    public sealed class WeaponModelTests {
        private readonly List<(int Target, int Damage)> _hits = new();
        private WeaponModel _weapon;

        /// <summary>
        /// 一秒で空になる検算用のレーザーを用意する
        /// </summary>
        [SetUp]
        public void SetUp() {
            _hits.Clear();
            var spec = new LaserSpec(1, 1, 13, 0.25m);
            var master = EquipmentSnapshot.Create(new BattleLaserTableData.Record(), 0, 0, 0, spec, 1, 80);
            _weapon = new LaserModel((IBattleLaserMaster)master, spec);
        }

        /// <summary>
        /// 空と同時の最終命中を含め、余った時間だけ装填を進める
        /// </summary>
        [Test]
        public void FinalHitPrecedesReload() {
            Tick(1.25f);
            CollectionAssert.AreEqual(new[] { (1, 3), (1, 3), (1, 3), (1, 4) }, _hits);
            Assert.That(_weapon.Reload, Is.EqualTo(0.75f));
            Assert.That(_weapon.Beaming, Is.False);
            Assert.That(_weapon.Fired, Is.False);
            Tick(0.75f);
            Tick(0.25f);
            Assert.That(_weapon.RequiresRelease, Is.True);
            Assert.That(_weapon.EnergyRatio, Is.EqualTo(1));
            Tick(0.1f, shoot: false);
            Tick(0.25f);
            Assert.That(_hits.Count, Is.EqualTo(5));
        }

        /// <summary>
        /// 標的変更と離脱で未完の時間と威力の端数を破棄する
        /// </summary>
        [Test]
        public void LostContactResetsAccumulation() {
            Tick(0.375f);
            Tick(0.125f, 2);
            Tick(0.125f, null);
            Tick(0.125f, 2);
            Assert.That(_hits.Count, Is.EqualTo(1));
            Tick(0.25f, 2);
            CollectionAssert.AreEqual(new[] { (1, 3), (2, 3) }, _hits);
        }

        /// <summary>
        /// 両種とも消費後にだけ手動装填を受け付ける
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void ManualReloadRequiresConsumption(bool laser) {
            if (!laser) {
                _weapon = new MachineGunModel((IBattleMachineGunMaster)EquipmentSnapshot.Create(new BattleMachineGunTableData.Record(), 2, 1, 0.1f, null, 1, 80));
            }
            Tick(0.1f, shoot: false, reload: true);
            Assert.That(_weapon.Reload, Is.Zero);
            Tick(0.1f);
            Tick(0.1f, reload: true);
            Assert.That(_weapon.Reload, Is.EqualTo(1));
            Tick(1);
            Assert.That(_weapon.RequiresRelease, Is.EqualTo(laser));
        }

        /// <summary>
        /// 命中が成立しない設定を拒否する
        /// </summary>
        [Test]
        public void RejectInvalidInterval() {
            Assert.Throws<ArgumentException>(() => new LaserSpec(1, 1, 13, 2));
            Assert.Throws<ArgumentException>(() => new LaserSpec(1, 1, 1, 0.25m));
        }

        /// <summary>
        /// 一回の入力と照射対象を渡して命中を記録する
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <param name="targetId">接触中の個体 ID</param>
        /// <param name="shoot">発射保持中か</param>
        /// <param name="reload">手動装填するか</param>
        private void Tick(float seconds, int? targetId = 1, bool shoot = true, bool reload = false) {
            _weapon.SetInput(new WeaponInput(shoot, false, reload));
            _weapon.Tick(seconds, true, targetId, (id, damage) => _hits.Add((id, damage)));
        }
    }
}
