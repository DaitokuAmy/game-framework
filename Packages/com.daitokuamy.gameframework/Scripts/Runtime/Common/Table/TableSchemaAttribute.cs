using System;

namespace GameFramework {
    /// <summary>
    /// JSON テーブルのスキーマ名を指定する
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class TableSchemaAttribute : Attribute {
        /// <summary>JSON の schema に指定する名前</summary>
        public string Name { get; }

        /// <summary>
        /// スキーマ名を指定する
        /// </summary>
        /// <param name="name">JSON の schema に指定する名前</param>
        public TableSchemaAttribute(string name) {
            Name = name;
        }
    }
}
