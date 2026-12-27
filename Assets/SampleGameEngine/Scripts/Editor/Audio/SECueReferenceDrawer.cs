using System.Collections.Generic;
using AudioConductor.Core.Models;
using UnityEditor;
using UnityEngine;

namespace SampleGameEngine.Editor {
    /// <summary>
    /// SE のキューシートとキューの選択欄を描画する
    /// </summary>
    [CustomPropertyDrawer(typeof(SECueReference))]
    internal sealed class SECueReferenceDrawer : PropertyDrawer {
        private const string CueSheetRoot = "Assets/SampleGameAssets/Audio/SE";

        private static List<CueSheetAsset> s_cueSheets;

        /// <summary>
        /// アセットの変更後に選択候補を読み直せるようにする
        /// </summary>
        static SECueReferenceDrawer() => EditorApplication.projectChanged += () => s_cueSheets = null;

        /// <inheritdoc/>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            label = EditorGUI.BeginProperty(position, label, property);
            var field = EditorGUI.PrefixLabel(position, label);
            var sheet = property.FindPropertyRelative("_sheetName");
            var cue = property.FindPropertyRelative("_cueId");
            var caption = sheet.hasMultipleDifferentValues || cue.hasMultipleDifferentValues
                ? "複数の値"
                : GetCaption(sheet.stringValue, cue.intValue);
            if (EditorGUI.DropdownButton(field, new GUIContent(caption), FocusType.Keyboard)) {
                ShowMenu(field, property, sheet.stringValue, cue.intValue);
            }
            EditorGUI.EndProperty();
        }

        /// <summary>
        /// 選択中の SE をシート名とキュー名で表示する
        /// </summary>
        /// <param name="sheetName">選択中のキューシート名</param>
        /// <param name="cueId">選択中のキュー ID</param>
        private string GetCaption(string sheetName, int cueId) {
            if (string.IsNullOrEmpty(sheetName)) {
                return "未設定";
            }

            foreach (var asset in GetCueSheets()) {
                if (asset.cueSheet.name != sheetName) {
                    continue;
                }
                foreach (var cue in asset.cueSheet.cueList) {
                    if (cue.cueId == cueId) {
                        return $"{sheetName}/{cue.name}";
                    }
                }
            }
            return $"{sheetName}/ID {cueId}（未解決）";
        }

        /// <summary>
        /// シートとキューを階層メニューで表示する
        /// </summary>
        /// <param name="field">選択欄の位置</param>
        /// <param name="property">再生する SE の参照</param>
        /// <param name="selectedSheetName">選択中のキューシート名</param>
        /// <param name="selectedCueId">選択中のキュー ID</param>
        private void ShowMenu(Rect field, SerializedProperty property, string selectedSheetName, int selectedCueId) {
            var targets = property.serializedObject.targetObjects;
            var path = property.propertyPath;
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("未設定"), string.IsNullOrEmpty(selectedSheetName), () => SetCue(targets, path, string.Empty, 0));
            foreach (var asset in GetCueSheets()) {
                var sheetName = asset.cueSheet.name;
                foreach (var cue in asset.cueSheet.cueList) {
                    var cueId = cue.cueId;
                    menu.AddItem(new GUIContent($"{sheetName}/{cue.name}"), sheetName == selectedSheetName && cueId == selectedCueId, () => SetCue(targets, path, sheetName, cueId));
                }
            }
            menu.DropDown(field);
        }

        /// <summary>
        /// Audio の SE 配下にあるキューシートを取得する
        /// </summary>
        private List<CueSheetAsset> GetCueSheets() {
            if (s_cueSheets != null) {
                return s_cueSheets;
            }

            s_cueSheets = new List<CueSheetAsset>();
            foreach (var guid in AssetDatabase.FindAssets("t:CueSheetAsset", new[] { CueSheetRoot })) {
                var asset = AssetDatabase.LoadAssetAtPath<CueSheetAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && !string.IsNullOrEmpty(asset.cueSheet.name)) {
                    s_cueSheets.Add(asset);
                }
            }
            s_cueSheets.Sort((left, right) => string.CompareOrdinal(left.cueSheet.name, right.cueSheet.name));
            return s_cueSheets;
        }

        /// <summary>
        /// 選択したシート名とキュー ID を保存する
        /// </summary>
        /// <param name="targets">編集対象のアセット</param>
        /// <param name="path">参照フィールドのパス</param>
        /// <param name="sheetName">選択されたキューシート名</param>
        /// <param name="cueId">選択されたキュー ID</param>
        private void SetCue(Object[] targets, string path, string sheetName, int cueId) {
            using var serialized = new SerializedObject(targets);
            var property = serialized.FindProperty(path);
            property.FindPropertyRelative("_sheetName").stringValue = sheetName;
            property.FindPropertyRelative("_cueId").intValue = cueId;
            serialized.ApplyModifiedProperties();
        }
    }
}
