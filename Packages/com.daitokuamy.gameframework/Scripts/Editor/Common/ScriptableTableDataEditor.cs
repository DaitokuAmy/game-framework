using System.Collections.Generic;
using UnityEditor;

namespace GameFramework.Editor {
    /// <summary>
    /// ScriptableTableData 用のエディタ拡張
    /// </summary>
    [CustomEditor(typeof(ScriptableTableData<,>), true)]
    public sealed class ScriptableTableDataEditor : UnityEditor.Editor {
        /// <inheritdoc/>
        public override void OnInspectorGUI() {
            base.OnInspectorGUI();
            serializedObject.Update();

            var records = serializedObject.FindProperty("_records");
            var firstRows = new Dictionary<object, int>();
            for (var i = 0; i < records.arraySize; i++) {
                var record = records.GetArrayElementAtIndex(i);
                var property = record.FindPropertyRelative("id") ?? record.FindPropertyRelative("_id");
                if (property == null || !TryReadId(property, out var id)) {
                    continue;
                }

                var row = i + 1;
                if (id is string text && string.IsNullOrWhiteSpace(text)) {
                    EditorGUILayout.HelpBox($"{row} 行目の ID が空です。", MessageType.Error);
                }
                else if (!firstRows.TryAdd(id, row)) {
                    EditorGUILayout.HelpBox($"{firstRows[id]} 行目と {row} 行目の ID が重複しています: {id}", MessageType.Error);
                }
            }
        }

        private static bool TryReadId(SerializedProperty property, out object id) {
            id = property.propertyType switch {
                SerializedPropertyType.String => property.stringValue,
                SerializedPropertyType.Integer => property.longValue,
                SerializedPropertyType.Enum => property.intValue,
                _ => null
            };
            return id != null;
        }
    }
}
