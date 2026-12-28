using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace GameFramework.Editor {
    /// <summary>
    /// インポート済みテーブルの行と入れ子のフィールドを表示する
    /// </summary>
    [CustomEditor(typeof(ScriptableTableDataImporter))]
    internal sealed class ScriptableTableDataImporterEditor : ScriptedImporterEditor {
        private const int PageSize = 100;
        private const float PreviewHeight = 360f;
        private const float RowHeight = 22f;
        private const float IndexWidth = 38f;
        private const float ColumnWidth = 136f;
        private const float ChildIndent = 16f;

        private readonly HashSet<string> _expandedPaths = new();
        private readonly Dictionary<string, int> _pagesByPath = new();
        private readonly Dictionary<string, object> _pendingValues = new();
        private readonly TableJsonEdits _jsonEdits = new();

        private SerializedObject _tableObject;
        private TableJsonCellEditor _cellEditor;
        private Vector2 _scrollPosition;
        private Vector2 _contentSize;
        private float _visibleWidth;
        private bool _showHorizontalScrollbar;
        private string _draftSource;
        private string _editError;

        /// <inheritdoc/>
        public override bool showImportedObject => false;

        /// <inheritdoc/>
        protected override bool needsApplyRevert => false;

        /// <inheritdoc/>
        public override void OnDisable() {
            _tableObject?.Dispose();
            _tableObject = null;
            base.OnDisable();
        }

        /// <inheritdoc/>
        public override void OnInspectorGUI() {
            var importer = (ScriptableTableDataImporter)target;
            var table = AssetDatabase.LoadMainAssetAtPath(importer.assetPath);
            if (table is not IJsonTableData) {
                EditorGUILayout.HelpBox("テーブルを表示できません。インポート結果を確認してください。", MessageType.Warning);
                return;
            }

            if (_tableObject == null || _tableObject.targetObject != table) {
                _tableObject?.Dispose();
                _tableObject = new SerializedObject(table);
            }

            _tableObject.UpdateIfRequiredOrScript();
            using var records = _tableObject.FindProperty("_records");
            EditorGUILayout.LabelField($"レコード ({records.arraySize})", EditorStyles.boldLabel);
            if (records.arraySize == 0) {
                return;
            }

            DrawEditControls(importer.assetPath, table.GetType());
            if (_cellEditor != null && _cellEditor.Draw()) {
                _cellEditor = null;
                EndCellInput();
                GUIUtility.ExitGUI();
            }

            var page = DrawPageControls(records, true);
            DrawPreview(records, page);
        }

        private void DrawEditControls(string path, Type tableType) {
            if (!string.IsNullOrEmpty(_editError)) {
                EditorGUILayout.HelpBox(_editError, MessageType.Error);
            }

            using (new EditorGUILayout.HorizontalScope()) {
                GUILayout.Label(_pendingValues.Count > 0 ? $"未適用 {_pendingValues.Count} セル" : "セルをクリックして編集",
                    EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(_pendingValues.Count == 0 || _cellEditor != null)) {
                    if (GUILayout.Button("適用")) {
                        ApplyEdits(path, tableType);
                    }

                    if (GUILayout.Button("取り消し")) {
                        ClearEdits();
                        GUIUtility.ExitGUI();
                    }
                }
            }
        }

        private void ApplyEdits(string path, Type tableType) {
            try {
                _jsonEdits.Apply(path, _draftSource, _pendingValues, tableType);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException) {
                _editError = exception.Message;
                GUIUtility.ExitGUI();
                return;
            }

            ClearEdits();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            GUIUtility.ExitGUI();
        }

        private void ClearEdits() {
            _pendingValues.Clear();
            _draftSource = null;
            _editError = null;
        }

        private void DrawPreview(SerializedProperty records, int page) {
            if (_showHorizontalScrollbar) {
                _scrollPosition.x = GUILayout.HorizontalScrollbar(
                    _scrollPosition.x, _visibleWidth, 0f, _contentSize.x);
            }

            var repaint = Event.current.type == EventType.Repaint;
            if (repaint) {
                _contentSize = Vector2.zero;
            }

            var verticalScrollbar = GUI.skin.verticalScrollbar;
            using (var scrollView = new EditorGUILayout.ScrollViewScope(
                       _scrollPosition, false, false, GUIStyle.none, verticalScrollbar, GUIStyle.none,
                       GUILayout.MaxHeight(PreviewHeight))) {
                _scrollPosition = scrollView.scrollPosition;
                DrawCollection(records, page);
            }

            if (repaint) {
                var viewport = GUILayoutUtility.GetLastRect();
                _visibleWidth = viewport.width;
                if (_contentSize.y > viewport.height) {
                    _visibleWidth -= verticalScrollbar.fixedWidth + verticalScrollbar.margin.left;
                }

                var needsScrollbar = _contentSize.x > _visibleWidth;
                if (needsScrollbar != _showHorizontalScrollbar) {
                    _showHorizontalScrollbar = needsScrollbar;
                    if (!needsScrollbar) {
                        _scrollPosition.x = 0f;
                    }

                    Repaint();
                }
            }
        }

        private int DrawPageControls(SerializedProperty collection, bool isRoot) {
            var count = collection.arraySize;
            var lastPage = (count - 1) / PageSize;
            if (lastPage == 0) {
                return 0;
            }

            var path = collection.propertyPath;
            _pagesByPath.TryGetValue(path, out var page);
            page = Mathf.Min(page, lastPage);
            var nextPage = page;
            using (new EditorGUILayout.HorizontalScope()) {
                var first = page * PageSize;
                var last = first + Mathf.Min(PageSize, count - first);
                GUILayout.Label($"{first + 1:N0}–{last:N0} / {count:N0}", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(page == 0)) {
                    if (GUILayout.Button(new GUIContent("‹", "前のページ"), GUILayout.Width(24f))) {
                        nextPage = page - 1;
                    }
                }

                EditorGUI.BeginChangeCheck();
                var pageNumber = EditorGUILayout.DelayedIntField(page + 1, GUILayout.Width(38f));
                if (EditorGUI.EndChangeCheck()) {
                    nextPage = Mathf.Clamp(pageNumber, 1, lastPage + 1) - 1;
                }

                GUILayout.Label($"/ {lastPage + 1}", EditorStyles.miniLabel, GUILayout.ExpandWidth(false));
                using (new EditorGUI.DisabledScope(page == lastPage)) {
                    if (GUILayout.Button(new GUIContent("›", "次のページ"), GUILayout.Width(24f))) {
                        nextPage = page + 1;
                    }
                }
            }

            if (nextPage != page) {
                _pagesByPath[path] = nextPage;
                if (isRoot) {
                    _scrollPosition.y = 0f;
                }

                GUIUtility.ExitGUI();
            }

            return page;
        }

        private void DrawCollection(SerializedProperty collection, int page) {
            var count = collection.arraySize;
            if (count == 0) {
                EditorGUILayout.LabelField("要素なし", EditorStyles.miniLabel);
                return;
            }

            var first = page * PageSize;
            var rowCount = Mathf.Min(PageSize, count - first);
            using var record = collection.GetArrayElementAtIndex(first);
            var columns = GetColumns(record);
            DrawHeader(columns);
            for (var i = 0; i < rowCount; i++) {
                if (i > 0) {
                    record.Next(false);
                }

                DrawRow(record, columns, first + i);
            }
        }

        private void DrawHeader(List<(string Name, GUIContent Header)> columns) {
            var rowRect = GetRowRect(columns.Count);
            DrawBackground(rowRect, EditorStyles.helpBox.normal.textColor, 0.13f);
            DrawLabel(new Rect(rowRect.x, rowRect.y, IndexWidth, RowHeight), new GUIContent("#"), EditorStyles.miniBoldLabel);
            for (var i = 0; i < columns.Count; i++) {
                DrawLabel(GetCellRect(rowRect, i), columns[i].Header, EditorStyles.miniBoldLabel);
            }
        }

        private void DrawRow(SerializedProperty record, List<(string Name, GUIContent Header)> columns, int index) {
            var rowRect = GetRowRect(columns.Count);
            DrawBackground(rowRect, EditorStyles.helpBox.normal.textColor, index % 2 == 0 ? 0.04f : 0.08f);
            DrawLabel(new Rect(rowRect.x, rowRect.y, IndexWidth, RowHeight), new GUIContent((index + 1).ToString()), EditorStyles.miniLabel);
            List<int> expandedColumns = null;
            for (var i = 0; i < columns.Count; i++) {
                using var property = GetCellProperty(record, columns[i].Name);
                if (property == null) {
                    continue;
                }

                DrawCell(GetCellRect(rowRect, i), property);
                if (_expandedPaths.Count > 0 && _expandedPaths.Contains(property.propertyPath)) {
                    expandedColumns ??= new List<int>();
                    expandedColumns.Add(i);
                }
            }

            if (expandedColumns == null) {
                return;
            }

            foreach (var indexInRow in expandedColumns) {
                var column = columns[indexInRow];
                using var property = GetCellProperty(record, column.Name);
                DrawExpandedCell(property, column.Header.text);
            }
        }

        private void DrawCell(Rect rect, SerializedProperty property) {
            if (IsCollection(property) || HasFields(property)) {
                var expanded = _expandedPaths.Contains(property.propertyPath);
                var label = IsCollection(property) ? $"要素 {property.arraySize} 件" : property.type;
                rect.xMin += 14f;
                rect.xMax -= 4f;
                EditorGUI.BeginChangeCheck();
                var nextExpanded = EditorGUI.Foldout(rect, expanded, label, true);
                if (EditorGUI.EndChangeCheck()) {
                    if (nextExpanded) {
                        _expandedPaths.Add(property.propertyPath);
                    }
                    else {
                        _expandedPaths.Remove(property.propertyPath);
                    }

                    GUIUtility.ExitGUI();
                }

                return;
            }

            if (property.propertyType is SerializedPropertyType.String or SerializedPropertyType.Boolean or
                SerializedPropertyType.Integer or SerializedPropertyType.Float or SerializedPropertyType.Enum) {
                DrawEditableCell(rect, property);
                return;
            }

            var value = GetValueText(property);
            DrawLabel(rect, new GUIContent(value), EditorStyles.label);
        }

        private void DrawEditableCell(Rect rect, SerializedProperty property) {
            var path = property.propertyPath;
            var hasPendingValue = _pendingValues.TryGetValue(path, out var pendingValue);
            if (hasPendingValue) {
                DrawBackground(rect, new Color(0.4f, 0.64f, 1f), 0.18f);
            }

            DrawBackground(new Rect(rect.xMax - 1, rect.y, 1, rect.height), EditorStyles.helpBox.normal.textColor, 0.13f);
            rect.xMin += 4f;
            rect.xMax -= 4f;
            var value = hasPendingValue ? Convert.ToString(pendingValue, CultureInfo.InvariantCulture) : GetValueText(property);
            var singleLine = value.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
            if (!GUI.Button(rect, new GUIContent(singleLine, $"クリックして編集\n{value}"), EditorStyles.label)) {
                return;
            }

            var original = property.boxedValue;
            if (property.propertyType == SerializedPropertyType.Enum) {
                var enumType = _jsonEdits.GetEnumType(_tableObject.targetObject.GetType(), path);
                if (enumType != null) {
                    original = Enum.ToObject(enumType, original);
                }
            }

            try {
                if (_pendingValues.Count == 0) {
                    _draftSource = File.ReadAllText(((ScriptableTableDataImporter)target).assetPath);
                    _editError = null;
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
                _editError = exception.Message;
                GUIUtility.ExitGUI();
                return;
            }

            EndCellInput();
            _cellEditor = new TableJsonCellEditor(property.displayName, pendingValue ?? original, editedValue => {
                if (Equals(editedValue, original)) {
                    _pendingValues.Remove(path);
                }
                else {
                    _pendingValues[path] = editedValue;
                }

                if (_pendingValues.Count == 0) {
                    ClearEdits();
                }

            });
            GUIUtility.ExitGUI();
        }

        private void EndCellInput() {
            GUIUtility.keyboardControl = 0;
            EditorGUIUtility.editingTextField = false;
        }

        private void DrawExpandedCell(SerializedProperty property, string label) {
            using (new EditorGUILayout.HorizontalScope()) {
                GUILayout.Space(ChildIndent);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox)) {
                    EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
                    if (IsCollection(property)) {
                        DrawCollection(property, DrawPageControls(property, false));
                    }
                    else {
                        var columns = GetColumns(property);
                        DrawHeader(columns);
                        DrawRow(property, columns, 0);
                    }
                }
                GUILayout.FlexibleSpace();
            }
        }

        private List<(string Name, GUIContent Header)> GetColumns(SerializedProperty record) {
            var columns = new List<(string Name, GUIContent Header)>();
            if (HasFields(record)) {
                using var sibling = record.Copy();
                using var end = record.GetEndProperty();
                if (sibling.NextVisible(true)) {
                    do {
                        if (SerializedProperty.EqualContents(sibling, end)) {
                            break;
                        }

                        var tooltip = string.IsNullOrEmpty(sibling.tooltip) ? sibling.name : $"{sibling.name}\n{sibling.tooltip}";
                        columns.Add((sibling.name, new GUIContent(sibling.name, tooltip)));
                    } while (sibling.NextVisible(false));
                }
            }

            if (columns.Count == 0) {
                columns.Add((null, new GUIContent("値")));
            }

            return columns;
        }

        private SerializedProperty GetCellProperty(SerializedProperty record, string fieldName) {
            return fieldName == null ? record.Copy() : record.FindPropertyRelative(fieldName);
        }

        private Rect GetRowRect(int columnCount) {
            var width = IndexWidth + columnCount * ColumnWidth;
            var rect = GUILayoutUtility.GetRect(width, RowHeight, GUILayout.Width(width));
            if (Event.current.type == EventType.Repaint) {
                _contentSize.x = Mathf.Max(_contentSize.x, rect.xMax);
                _contentSize.y = Mathf.Max(_contentSize.y, rect.yMax);
            }

            return rect;
        }

        private Rect GetCellRect(Rect row, int index) {
            return new Rect(row.x + IndexWidth + index * ColumnWidth, row.y, ColumnWidth, row.height);
        }

        private void DrawBackground(Rect rect, Color color, float alpha) {
            color.a = alpha;
            EditorGUI.DrawRect(rect, color);
        }

        private void DrawLabel(Rect rect, GUIContent content, GUIStyle style) {
            DrawBackground(new Rect(rect.xMax - 1, rect.y, 1, rect.height), EditorStyles.helpBox.normal.textColor, 0.13f);
            rect.xMin += 4f;
            rect.xMax -= 4f;
            GUI.Label(rect, content, style);
        }

        private bool IsCollection(SerializedProperty property) {
            return property.propertyType != SerializedPropertyType.String && property.isArray;
        }

        private bool HasFields(SerializedProperty property) {
            return property.propertyType != SerializedPropertyType.String && !property.isArray && property.hasVisibleChildren;
        }

        private string GetValueText(SerializedProperty property) {
            switch (property.propertyType) {
                case SerializedPropertyType.Enum:
                    var names = property.enumDisplayNames;
                    var index = property.enumValueIndex;
                    return index >= 0 && index < names.Length ? names[index] : property.intValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.ObjectReference:
                    return property.objectReferenceValue != null ? property.objectReferenceValue.name : "なし";
                case SerializedPropertyType.Generic:
                case SerializedPropertyType.ManagedReference:
                    return "—";
                default:
                    return System.Convert.ToString(property.boxedValue, CultureInfo.InvariantCulture) ?? string.Empty;
            }
        }
    }
}
