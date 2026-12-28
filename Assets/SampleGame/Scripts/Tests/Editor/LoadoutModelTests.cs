using System.Linq;
using NUnit.Framework;
using SampleGame.Core;
using SampleGame.Game.Infrastructure;
using SampleGame.Infrastructure;
using UnityEditor;
using UnityEngine;
using SampleGame.Game.Core;
using SampleGame.OutGame.Domain;

namespace SampleGame.Tests {
    /// <summary>
    /// 兵装保存の確定と復元を実際の武器マスターで検証する
    /// </summary>
    public sealed class LoadoutModelTests {
        private EquipmentCatalog _catalog;
        private LoadoutModel _model;

        /// <summary>
        /// 新規開始時の候補を用意する
        /// </summary>
        [SetUp]
        public void SetUp() {
            const string prefix = "Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_";
            var guns = AssetDatabase.LoadAssetAtPath<BattleMachineGunTableData>(prefix + "machine_gun_table.gftable");
            var lasers = AssetDatabase.LoadAssetAtPath<BattleLaserTableData>(prefix + "laser_table.gftable");
            _catalog = guns.Records.Concat<IBattleWeaponMaster>(lasers.Records).CreateCatalog();
            _model = new LoadoutModel();
            _model.Restore(_catalog, LoadStatus.Missing, null);
        }

        /// <summary>
        /// 初期保存と兵科変更の失敗で確定状態が変わらないことを確認する
        /// </summary>
        /// <param name="outcome">失敗または取消</param>
        [TestCase(SaveOutcome.Failed)]
        [TestCase(SaveOutcome.Canceled)]
        public void FailedSaveKeepsSelection(SaveOutcome outcome) {
            Assert.That(_model.TryBeginSave("0001", out var initial), Is.True);
            CollectionAssert.AreEquivalent(new[] { "0001", "0002" }, initial.ownedWeaponIds);
            Assert.That(_model.TryBeginSave("0001", out _), Is.False);
            _model.CompleteSave(outcome);
            Assert.That(_model.Confirmed, Is.Null);
            Assert.That(_model.TryBeginSave("0001", out _), Is.True);
            _model.CompleteSave(SaveOutcome.Succeeded);
            Assert.That(_model.TryBeginSave("0002", out _), Is.True);
            _model.CompleteSave(outcome);
            Assert.That(_model.Confirmed, Is.EqualTo(SortieRole.Ranger));
        }

        /// <summary>
        /// 兵科を往復しても未装備武器の強化値を保持する
        /// </summary>
        [Test]
        public void RestorePreservesProgress() {
            Assert.That(_model.TryBeginSave("0001", out var data), Is.True);
            _model.CompleteSave(SaveOutcome.Succeeded);
            data.progress = new[] { new LoadoutSaveData.WeaponProgress { weaponId = "0001", level = 3, powerLevel = 1 } };
            _model.Restore(_catalog, LoadStatus.Loaded, data);
            Assert.That(_model.TryBeginSave("0002", out var changed), Is.True);
            _model.CompleteSave(SaveOutcome.Succeeded);
            var restored = JsonUtility.FromJson<LoadoutSaveData>(JsonUtility.ToJson(changed));
            _model.Restore(_catalog, LoadStatus.Loaded, restored);
            Assert.That(_model.Confirmed, Is.EqualTo(SortieRole.WingDiver));
            Assert.That(_model.TryBeginSave("0001", out var returned), Is.True);
            Assert.That(returned.progress[0].level, Is.EqualTo(3));
            Assert.That(_model.TryResolve("0001", out var weapon), Is.True);
            Assert.That(weapon.Power, Is.EqualTo(31));
            _model.CompleteSave(SaveOutcome.Succeeded);
            Assert.That(_model.Confirmed, Is.EqualTo(SortieRole.Ranger));
        }

        /// <summary>
        /// 対応兵科の所持武器だけを候補にし、保存成功時だけ装備を替える
        /// </summary>
        [Test]
        public void EquipmentChangePreservesConfirmedRole() {
            var definition = new BattleMachineGunTableData.Record {
                id = "0101", roleId = "0001", assetKey = "wpn_0001_00", dataKey = "0001", initiallyOwned = true
            };
            var alternative = EquipmentSnapshot.Create(definition, 16, 42, 0.2f, null, 1.5f, 90);
            _catalog.Add(alternative, new[] { 0 }, new[] { 0 }, new[] { 0f }, new[] { 0f });
            _model.Restore(_catalog, LoadStatus.Missing, null);
            Assert.That(_model.TryBeginSave("0001", out _), Is.True);
            _model.CompleteSave(SaveOutcome.Succeeded);
            Assert.That(_model.TryBeginSave("0002", out _), Is.True);
            _model.CompleteSave(SaveOutcome.Succeeded);

            Assert.That(_model.GetAvailableWeapons("0001").Select(weapon => weapon.Id), Is.EquivalentTo(new[] { "0001", "0101" }));
            Assert.That(_model.TryBeginEquipmentSave("0001", "0002", out _), Is.False);
            Assert.That(_model.TryBeginEquipmentSave("0001", "0101", out _), Is.True);
            _model.CompleteSave(SaveOutcome.Failed);
            Assert.That(_model.TryResolve("0001", out var original), Is.True);
            Assert.That(original.Id, Is.EqualTo("0001"));

            Assert.That(_model.TryBeginEquipmentSave("0001", "0101", out var saved), Is.True);
            _model.CompleteSave(SaveOutcome.Succeeded);
            _model.Restore(_catalog, LoadStatus.Loaded, saved);
            Assert.That(_model.Confirmed, Is.EqualTo(SortieRole.WingDiver));
            Assert.That(_model.TryResolve("0001", out var equipped), Is.True);
            Assert.That(equipped.Id, Is.EqualTo("0101"));
        }

        /// <summary>
        /// 他兵科の武器と読込不能なファイルを使った出撃を防ぐ
        /// </summary>
        [Test]
        public void InvalidEquipmentCannotBeConfirmed() {
            Assert.That(_model.TryBeginSave("0001", out var data), Is.True);
            _model.CompleteSave(SaveOutcome.Succeeded);
            data.equipment[0].weaponId = "0002";
            _model.Restore(_catalog, LoadStatus.Loaded, data);
            Assert.That(_model.Confirmed, Is.Null);
            Assert.That(_model.TryBeginSave("0001", out _), Is.False);
            Assert.That(_model.TryBeginSave("0002", out _), Is.True);
            _model.CompleteSave(SaveOutcome.Succeeded);
            _model.Restore(_catalog, LoadStatus.Unreadable, null);
            Assert.That(_model.Initial, Is.False);
            Assert.That(_model.TryBeginSave("0001", out _), Is.False);
        }
    }
}
