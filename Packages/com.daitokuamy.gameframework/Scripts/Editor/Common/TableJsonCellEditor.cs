using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace GameFramework.Editor {
    /// <summary>
    /// テーブルのセル一つを編集する
    /// </summary>
    internal sealed class TableJsonCellEditor {
        private const float InputHeight = 48f;

        private readonly string _label;
        private readonly Type _valueType;
        private readonly Action<object> _confirm;

        private object _value;
        private string _text;

        /// <summary>
        /// 編集するセルと確定時の処理を設定する
        /// </summary>
        /// <param name="label">フィールド名</param>
        /// <param name="value">現在値</param>
        /// <param name="confirm">編集値の確定先</param>
        public TableJsonCellEditor(string label, object value, Action<object> confirm) {
            _label = label;
            _valueType = value.GetType();
            _confirm = confirm;
            _value = value;
            _text = Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// セルの入力欄を表示し、確定またはキャンセルで true を返す
        /// </summary>
        public bool Draw() {
            EditorGUILayout.LabelField(_label, EditorStyles.boldLabel);
            var inputRect = GUILayoutUtility.GetRect(0f, InputHeight, GUILayout.ExpandWidth(true));
            var singleLineRect = new Rect(inputRect.x, inputRect.y, inputRect.width, EditorGUIUtility.singleLineHeight);
            var valid = true;
            switch (_value) {
                case bool enabled:
                    _value = EditorGUI.Toggle(singleLineRect, enabled);
                    break;
                case Enum choice:
                    _value = choice.GetType().IsDefined(typeof(FlagsAttribute), false)
                        ? EditorGUI.EnumFlagsField(singleLineRect, choice)
                        : EditorGUI.EnumPopup(singleLineRect, choice);
                    break;
                case string content:
                    _value = EditorGUI.TextArea(inputRect, content);
                    break;
                default:
                    _text = EditorGUI.TextField(singleLineRect, _text);
                    valid = TryReadNumber();
                    if (!valid) {
                        var messageRect = inputRect;
                        messageRect.yMin = singleLineRect.yMax + EditorGUIUtility.standardVerticalSpacing;
                        EditorGUI.HelpBox(messageRect, "型の範囲内の数値を入力してください。", MessageType.Warning);
                    }
                    break;
            }

            using (new EditorGUILayout.HorizontalScope()) {
                using (new EditorGUI.DisabledScope(!valid)) {
                    if (GUILayout.Button("変更を保留")) {
                        _confirm(_value);
                        return true;
                    }
                }

                return GUILayout.Button("キャンセル");
            }
        }

        private bool TryReadNumber() {
            try {
                var value = Convert.ChangeType(_text, _valueType, CultureInfo.InvariantCulture);
                if ((value is float single && !float.IsFinite(single)) ||
                    (value is double number && !double.IsFinite(number))) {
                    return false;
                }

                _value = value;
                return true;
            }
            catch (FormatException) {
                return false;
            }
            catch (OverflowException) {
                return false;
            }
        }
    }
}
