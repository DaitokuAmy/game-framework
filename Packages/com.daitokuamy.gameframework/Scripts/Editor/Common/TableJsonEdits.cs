using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace GameFramework.Editor {
    /// <summary>
    /// 保留したセルの値を JSON の対応箇所に反映する
    /// </summary>
    internal sealed class TableJsonEdits {
        /// <summary>
        /// Unity のプロパティパスに対応する列挙型を取得する
        /// </summary>
        /// <param name="tableType">テーブル型</param>
        /// <param name="propertyPath">セルのプロパティパス</param>
        public Type GetEnumType(Type tableType, string propertyPath) {
            var type = tableType;
            foreach (var part in ToJsonPath(propertyPath).Split('.')) {
                var bracket = part.IndexOf('[');
                var fieldName = bracket < 0 ? part : part.Substring(0, bracket);
                if (fieldName == "records" && type == tableType) {
                    fieldName = "_records";
                }

                var field = FindField(type, fieldName);
                if (field == null) {
                    return null;
                }

                type = field.FieldType;
                if (bracket >= 0) {
                    type = type.IsArray ? type.GetElementType() : type.GenericTypeArguments[0];
                }
            }

            return type.IsEnum ? type : null;
        }

        /// <summary>
        /// 変更内容を検証し、元の JSON を置き換える
        /// </summary>
        /// <param name="path">編集元のパス</param>
        /// <param name="source">編集開始時の JSON</param>
        /// <param name="changes">セルのプロパティパスと更新値</param>
        /// <param name="tableType">インポート先のテーブル型</param>
        public void Apply(string path, string source, IReadOnlyDictionary<string, object> changes, Type tableType) {
            using var jsonReader = new JsonTextReader(new StringReader(source)) { DateParseHandling = DateParseHandling.None };
            var json = JObject.Load(jsonReader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            foreach (var change in changes) {
                SetValue(json, ToJsonPath(change.Key), change.Value);
            }

            var updatedSource = json.ToString(Formatting.Indented) + "\n";
            var preview = ScriptableObject.CreateInstance(tableType);
            try {
                if (!((IJsonTableData)preview).TryReadJson(updatedSource, out var error)) {
                    throw new InvalidOperationException(error);
                }
            }
            finally {
                UnityEngine.Object.DestroyImmediate(preview);
            }

            if (File.ReadAllText(path) != source) {
                throw new InvalidOperationException("編集中に JSON ファイルが更新されました。取り消してから編集し直してください。");
            }

            var temporaryPath = Path.Combine(Path.GetDirectoryName(path), $".{Guid.NewGuid():N}.tmp");
            try {
                File.WriteAllText(temporaryPath, updatedSource);
                File.Replace(temporaryPath, path, null);
            }
            finally {
                File.Delete(temporaryPath);
            }
        }

        private string ToJsonPath(string propertyPath) {
            return "records" + propertyPath.Substring("_records".Length).Replace(".Array.data[", "[");
        }

        private FieldInfo FindField(Type type, string name) {
            while (type != null) {
                var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) {
                    return field;
                }

                type = type.BaseType;
            }

            return null;
        }

        private void SetValue(JObject json, string path, object value) {
            if (value is Enum choice) {
                value = Convert.ChangeType(choice, Enum.GetUnderlyingType(choice.GetType()), CultureInfo.InvariantCulture);
            }

            var replacement = JToken.FromObject(value);
            var token = json.SelectToken(path);
            if (token != null) {
                token.Replace(replacement);
                return;
            }

            var separator = path.LastIndexOf('.');
            if (separator >= 0 && json.SelectToken(path.Substring(0, separator)) is JObject parent) {
                parent[path.Substring(separator + 1)] = replacement;
                return;
            }

            throw new InvalidOperationException($"JSON の編集先が見つかりません: {path}");
        }
    }
}
