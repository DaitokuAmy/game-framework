using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GameFramework {
    /// <summary>
    /// レコードを一意な ID で検索できるテーブル
    /// </summary>
    public class ScriptableTableData<TKey, TRecord> : ScriptableObject, IJsonTableData
        where TRecord : ITableRecord<TKey> {
        /// <summary>
        /// JSON テーブルのレコード一覧
        /// </summary>
        [Serializable]
        private sealed class JsonRecords {
            [SerializeField]
            private TRecord[] records = null;

            /// <summary>JSON から読み込んだレコード一覧</summary>
            public TRecord[] Records => records;
        }

        [SerializeField, Tooltip("レコード一覧")]
        private TRecord[] _records;

        private IReadOnlyList<TRecord> _recordView;
        private Dictionary<TKey, TRecord> _recordMap;

        /// <summary>テーブルに格納された順序で並ぶレコード一覧</summary>
        public IReadOnlyList<TRecord> Records => _records == null ? Array.Empty<TRecord>() : _recordView ??= Array.AsReadOnly(_records);

        private void OnValidate() {
            RefreshRecordMap();
        }

        /// <summary>
        /// レコードを置き換え、検索用キャッシュを更新する
        /// </summary>
        /// <param name="records">格納するレコード一覧</param>
        public void SetRecords(IEnumerable<TRecord> records) {
            _records = records?.ToArray() ?? Array.Empty<TRecord>();
            RefreshRecordMap();
        }

        /// <summary>
        /// ID に対応するレコードを検索する
        /// </summary>
        /// <param name="id">検索する ID</param>
        /// <returns>見つかったレコード。存在しない場合は既定値</returns>
        public TRecord FindById(TKey id) => TryGet(id, out var record) ? record : default;

        /// <summary>
        /// ID に対応するレコードが存在するか確認する
        /// </summary>
        /// <param name="id">検索する ID</param>
        public bool Contains(TKey id) => TryGet(id, out _);

        /// <summary>
        /// ID に対応するレコードを取得する
        /// </summary>
        /// <param name="id">検索する ID</param>
        /// <param name="record">取得したレコード</param>
        /// <returns>レコードが見つかった場合は true</returns>
        public bool TryGet(TKey id, out TRecord record) {
            if (!IsValidId(id)) {
                record = default;
                return false;
            }

            if (_recordMap == null) {
                RefreshRecordMap();
            }

            return _recordMap.TryGetValue(id, out record);
        }

        /// <summary>
        /// 格納済みのレコードから検索用キャッシュを再構築する
        /// </summary>
        public void RefreshRecordMap() {
            _recordView = null;
            _recordMap ??= new Dictionary<TKey, TRecord>();
            _recordMap.Clear();

            var records = Records;
            for (var i = 0; i < records.Count; i++) {
                var record = records[i];
                if (record is null || !IsValidId(record.Id)) {
                    Debug.LogWarning($"[{name}] {i + 1} 行目にレコードまたは有効な ID がありません。", this);
                    continue;
                }

                var id = record.Id;
                if (_recordMap.ContainsKey(id)) {
                    Debug.LogWarning($"[{name}] {i + 1} 行目の ID が重複しています: {id}", this);
                }

                _recordMap[id] = record;
            }
        }

        /// <inheritdoc/>
        bool IJsonTableData.TryReadJson(string json, out string error) {
            var records = JsonUtility.FromJson<JsonRecords>(json)?.Records;
            if (records == null) {
                error = "テーブルの records に配列を指定してください。";
                return false;
            }

            var rowsById = new Dictionary<TKey, int>();
            for (var i = 0; i < records.Length; i++) {
                var record = records[i];
                var row = i + 1;
                if (record is null || !IsValidId(record.Id)) {
                    error = $"{row} 行目にレコードまたは有効な ID がありません。";
                    return false;
                }

                if (!rowsById.TryAdd(record.Id, row)) {
                    error = $"{rowsById[record.Id]} 行目と {row} 行目の ID が重複しています: {record.Id}";
                    return false;
                }
            }

            SetRecords(records);
            error = null;
            return true;
        }

        private static bool IsValidId(TKey id) => id is not null && (id is not string text || !string.IsNullOrWhiteSpace(text));
    }
}
