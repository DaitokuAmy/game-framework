using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GameFramework {
    /// <summary>
    /// 同じグループ ID を持つ複数のレコードを検索できるテーブル
    /// </summary>
    public abstract class ScriptableGroupedTableData<TKey, TRecord> : ScriptableObject
        where TRecord : ScriptableGroupedTableData<TKey, TRecord>.IRecord {
        /// <summary>
        /// グループテーブルに保持するレコード
        /// </summary>
        public interface IRecord {
            /// <summary>所属グループの ID</summary>
            TKey GroupId { get; }
        }

        [SerializeField, Tooltip("レコード一覧")]
        private TRecord[] _records;

        private IReadOnlyList<TRecord> _recordView;
        private Dictionary<TKey, IReadOnlyList<TRecord>> _groups;

        /// <summary>テーブルに格納された順序で並ぶレコード一覧</summary>
        public IReadOnlyList<TRecord> Records => _records == null ? Array.Empty<TRecord>() : _recordView ??= Array.AsReadOnly(_records);

        /// <summary>
        /// レコードを置き換え、検索用キャッシュを更新する
        /// </summary>
        /// <param name="records">格納するレコード一覧</param>
        public void SetRecords(IEnumerable<TRecord> records) {
            _records = records?.ToArray() ?? Array.Empty<TRecord>();
            RefreshRecordMap();
        }

        /// <summary>
        /// グループに属するレコードを格納順で取得する
        /// </summary>
        /// <param name="groupId">検索するグループ ID</param>
        public IReadOnlyList<TRecord> FindByGroupId(TKey groupId) {
            TryGetGroup(groupId, out var records);
            return records;
        }

        /// <summary>
        /// グループが存在するか確認する
        /// </summary>
        /// <param name="groupId">検索するグループ ID</param>
        public bool ContainsGroup(TKey groupId) => TryGetGroup(groupId, out _);

        /// <summary>
        /// グループに属するレコードを取得する
        /// </summary>
        /// <param name="groupId">検索するグループ ID</param>
        /// <param name="records">見つかったレコード一覧。存在しない場合は空の一覧</param>
        /// <returns>グループが見つかった場合は true</returns>
        public bool TryGetGroup(TKey groupId, out IReadOnlyList<TRecord> records) {
            if (IsValidGroupId(groupId)) {
                if (_groups == null) {
                    RefreshRecordMap();
                }

                if (_groups.TryGetValue(groupId, out records)) {
                    return true;
                }
            }

            records = Array.Empty<TRecord>();
            return false;
        }

        /// <summary>
        /// 格納済みのレコードからグループ検索用キャッシュを再構築する
        /// </summary>
        public void RefreshRecordMap() {
            _recordView = null;
            var groups = new Dictionary<TKey, List<TRecord>>();
            var records = Records;
            for (var i = 0; i < records.Count; i++) {
                var record = records[i];
                if (record is null || !IsValidGroupId(record.GroupId)) {
                    Debug.LogWarning($"[{name}] {i + 1} 行目にレコードまたは有効なグループ ID がありません。", this);
                    continue;
                }

                var groupId = record.GroupId;
                if (!groups.TryGetValue(groupId, out var group)) {
                    group = new List<TRecord>();
                    groups.Add(groupId, group);
                }

                group.Add(record);
            }

            _groups = groups.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<TRecord>)pair.Value.AsReadOnly());
        }

        private void OnValidate() {
            RefreshRecordMap();
        }

        private static bool IsValidGroupId(TKey id) => id is not null && (id is not string text || !string.IsNullOrWhiteSpace(text));
    }
}
