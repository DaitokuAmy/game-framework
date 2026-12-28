using System;
using UnityEngine;

namespace GameFramework.Tests {
    /// <summary>
    /// 入れ子の構造体と配列を持つインポート検証用のテーブル
    /// </summary>
    [TableSchema("game-framework-test-nested-table")]
    internal sealed class JsonImportTestTable : ScriptableTableData<string, JsonImportTestTable.Record> {
        /// <summary>
        /// 配列を保持する構造体
        /// </summary>
        [Serializable]
        public struct Batch {
            [SerializeField]
            private int[] _values;

            /// <summary>構造体に含まれる値</summary>
            public int[] Values => _values;
        }

        /// <summary>
        /// 構造体の配列を持つテーブルの行
        /// </summary>
        [Serializable]
        public sealed class Record : ITableRecord<string> {
            [SerializeField]
            private string _id;
            [SerializeField]
            private Batch[] _batches;

            /// <inheritdoc/>
            public string Id => _id;
            /// <summary>構造体の配列</summary>
            public Batch[] Batches => _batches;
        }
    }
}
