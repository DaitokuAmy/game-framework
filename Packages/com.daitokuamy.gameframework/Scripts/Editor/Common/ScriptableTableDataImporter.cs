using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace GameFramework.Editor {
    /// <summary>
    /// JSON テーブルから型付きのテーブルアセットを生成する
    /// </summary>
    [ScriptedImporter(1, "gftable")]
    public sealed class ScriptableTableDataImporter : ScriptedImporter {
        /// <summary>
        /// JSON からインポート先のスキーマ名を読み取る
        /// </summary>
        [Serializable]
        private sealed class Header {
            [SerializeField]
            private string schema = null;

            public string Schema => schema;
        }

        /// <inheritdoc/>
        public override void OnImportAsset(AssetImportContext context) {
            var json = File.ReadAllText(context.assetPath);
            ScriptableObject asset = null;
            try {
                var schema = JsonUtility.FromJson<Header>(json)?.Schema;
                if (string.IsNullOrWhiteSpace(schema)) {
                    context.LogImportError("テーブルの schema を指定してください。");
                    return;
                }

                var tableType = FindTableType(context, schema);
                if (tableType == null) {
                    return;
                }

                asset = ScriptableObject.CreateInstance(tableType);
                asset.name = Path.GetFileNameWithoutExtension(context.assetPath);
                if (!((IJsonTableData)asset).TryReadJson(json, out var error)) {
                    context.LogImportError(error);
                    return;
                }

                context.AddObjectToAsset("table", asset);
                context.SetMainObject(asset);
                asset = null;
            }
            catch (ArgumentException exception) {
                context.LogImportError(exception.Message);
            }
            finally {
                if (asset != null) {
                    DestroyImmediate(asset);
                }
            }
        }

        private Type FindTableType(AssetImportContext context, string schema) {
            Type tableType = null;
            foreach (var type in TypeCache.GetTypesWithAttribute<TableSchemaAttribute>()) {
                if (type.GetCustomAttribute<TableSchemaAttribute>().Name != schema) {
                    continue;
                }

                if (tableType != null) {
                    context.LogImportError($"スキーマ '{schema}' が {tableType.FullName} と {type.FullName} に重複しています。");
                    return null;
                }

                tableType = type;
            }

            if (tableType == null) {
                context.LogImportError($"スキーマ '{schema}' に対応するテーブル型がありません。");
                return null;
            }

            if (tableType.IsAbstract || tableType.ContainsGenericParameters ||
                !typeof(ScriptableObject).IsAssignableFrom(tableType) || !typeof(IJsonTableData).IsAssignableFrom(tableType)) {
                context.LogImportError($"{tableType.FullName} は生成可能な ScriptableTableData 型である必要があります。");
                return null;
            }

            return tableType;
        }
    }
}
