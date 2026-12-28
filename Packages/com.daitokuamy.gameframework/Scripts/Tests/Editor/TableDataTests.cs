using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameFramework.Tests {
    /// <summary>
    /// テーブル基底の検索とシリアライズの回帰テスト
    /// </summary>
    public sealed class TableDataTests {
        /// <summary>
        /// 未設定のテーブルから空の一覧と検索失敗を取得する
        /// </summary>
        [Test]
        public void EmptyTable_ReturnsEmptyRecordsAndMissingId() {
            var table = ScriptableObject.CreateInstance<UniqueTable>();
            try {
                Assert.That(table.Records, Is.Empty);
                Assert.That(table.Contains("0001"), Is.False);
                Assert.That(table.TryGet(null, out _), Is.False);
            }
            finally {
                UnityEngine.Object.DestroyImmediate(table);
            }
        }

        /// <summary>
        /// 既存のシリアライズ項目からゼロ埋め ID を保持して読み込む
        /// </summary>
        [Test]
        public void SerializedRecords_PreserveIdsAndRefreshOnEdit() {
            var table = ScriptableObject.CreateInstance<UniqueTable>();
            try {
                using var serialized = new SerializedObject(table);
                var records = serialized.FindProperty("_records");
                records.arraySize = 2;
                records.GetArrayElementAtIndex(0).FindPropertyRelative("_id").stringValue = "0002";
                records.GetArrayElementAtIndex(1).FindPropertyRelative("_id").stringValue = "0001";
                serialized.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(table.Records[0].Id, Is.EqualTo("0002"));
                Assert.That(table.FindById("0001").Id, Is.EqualTo("0001"));
                Assert.That(table.Contains("1"), Is.False);

                serialized.Update();
                records.GetArrayElementAtIndex(1).FindPropertyRelative("_id").stringValue = "0003";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(table.Contains("0001"), Is.False);
                Assert.That(table.Contains("0003"), Is.True);
            }
            finally {
                UnityEngine.Object.DestroyImmediate(table);
            }
        }

        /// <summary>
        /// 重複を報告し、後勝ちとレコード差し替え時の検索結果を検証する
        /// </summary>
        [Test]
        public void DuplicateIds_ReportWarningAndRetainLastRecord() {
            var table = ScriptableObject.CreateInstance<UniqueTable>();
            try {
                table.name = "MissionTable";
                var first = new UniqueRecord("0001");
                var last = new UniqueRecord("0001");
                LogAssert.Expect(LogType.Warning, "[MissionTable] 2 行目の ID が重複しています: 0001");
                table.SetRecords(new[] { first, last });

                Assert.That(table.TryGet("0001", out var result), Is.True);
                Assert.That(result, Is.SameAs(last));

                var replacement = new[] { new UniqueRecord("0002") };
                table.SetRecords(replacement);
                replacement[0] = first;
                Assert.That(table.Records[0].Id, Is.EqualTo("0002"));
                Assert.That(table.Contains("0001"), Is.False);
                Assert.That(table.Contains("0002"), Is.True);
            }
            finally {
                UnityEngine.Object.DestroyImmediate(table);
            }
        }

        /// <summary>
        /// グループ内の格納順、存在しないキー、再設定後の検索結果を検証する
        /// </summary>
        [Test]
        public void GroupedTable_ReturnsOrderedRecordsAndReplacesGroups() {
            var table = ScriptableObject.CreateInstance<GroupedTable>();
            try {
                var first = new GroupedRecord("rewards");
                var second = new GroupedRecord("rewards");
                var other = new GroupedRecord("other");
                table.SetRecords(new[] { first, other, second });

                Assert.That(table.FindByGroupId("rewards"), Is.EqualTo(new[] { first, second }));
                Assert.That(table.TryGetGroup(null, out var missing), Is.False);
                Assert.That(missing, Is.Empty);

                table.SetRecords(new[] { other });
                Assert.That(table.ContainsGroup("rewards"), Is.False);
                Assert.That(table.ContainsGroup("other"), Is.True);
            }
            finally {
                UnityEngine.Object.DestroyImmediate(table);
            }
        }

        /// <summary>
        /// インポートと再インポートで入れ子の配列とメインアセットの参照を保持する
        /// </summary>
        [Test]
        public void JsonImport_PreservesNestedArraysAndAssetIdentity() {
            var path = $"Assets/{Guid.NewGuid():N}.gftable";
            const string json = "{\"schema\":\"game-framework-test-nested-table\",\"records\":[" +
                                "{\"_id\":\"0001\",\"_batches\":[{\"_values\":[3,5]},{\"_values\":[8]}]}]}";
            try {
                File.WriteAllText(path, json);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var table = AssetDatabase.LoadAssetAtPath<JsonImportTestTable>(path);
                Assert.That(table, Is.Not.Null);
                Assert.That(table.FindById("0001").Batches[0].Values, Is.EqualTo(new[] { 3, 5 }));
                Assert.That(table.FindById("0001").Batches[1].Values, Is.EqualTo(new[] { 8 }));
                Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(table, out var guid, out long fileId), Is.True);

                File.WriteAllText(path, json.Replace("[3,5]", "[13,21]"));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                table = AssetDatabase.LoadAssetAtPath<JsonImportTestTable>(path);
                Assert.That(table.FindById("0001").Batches[0].Values, Is.EqualTo(new[] { 13, 21 }));
                Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(table, out var nextGuid, out long nextFileId), Is.True);
                Assert.That(nextGuid, Is.EqualTo(guid));
                Assert.That(nextFileId, Is.EqualTo(fileId));
            }
            finally {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private sealed class UniqueTable : ScriptableTableData<string, UniqueRecord> {
        }

        [Serializable]
        private sealed class UniqueRecord : ITableRecord<string> {
            [SerializeField]
            private string _id;

            public string Id => _id;

            public UniqueRecord(string id) {
                _id = id;
            }
        }

        private sealed class GroupedTable : ScriptableGroupedTableData<string, GroupedRecord> {
        }

        [Serializable]
        private sealed class GroupedRecord : ScriptableGroupedTableData<string, GroupedRecord>.IRecord {
            [SerializeField]
            private string _groupId;

            public string GroupId => _groupId;

            public GroupedRecord(string groupId) {
                _groupId = groupId;
            }
        }
    }
}
