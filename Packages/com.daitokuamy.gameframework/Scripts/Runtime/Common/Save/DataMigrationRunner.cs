using System;
using System.Collections.Generic;

namespace GameFramework {
    /// <summary>登録済みの移行処理を順番に実行する</summary>
    /// <typeparam name="TData">移行対象の参照型</typeparam>
    public sealed class DataMigrationRunner<TData> where TData : class {
        /// <summary>データを現在のスキーマバージョンまで移行する</summary>
        /// <remarks>
        /// 移行経路の検証を済ませてからデータを変更する
        /// 個別の移行処理が失敗するとデータは途中まで変更される場合があるため、保存用に読み込んだ新しいインスタンスを渡す
        /// </remarks>
        /// <param name="data">移行対象のデータ</param>
        /// <param name="sourceVersion">移行前のバージョン</param>
        /// <param name="schema">適用するスキーマ</param>
        /// <param name="migratedVersion">移行後のバージョン</param>
        /// <returns>移行処理を適用した場合は true</returns>
        public bool Migrate(TData data, int sourceVersion, IDataSchema<TData> schema, out int migratedVersion) {
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }

            if (schema == null) {
                throw new ArgumentNullException(nameof(schema));
            }

            var currentVersion = schema.CurrentVersion;
            if (currentVersion < 0) {
                throw new InvalidOperationException("The current schema version must be non-negative.");
            }

            if (sourceVersion < 0 || sourceVersion > currentVersion) {
                throw new ArgumentOutOfRangeException(nameof(sourceVersion));
            }

            var migrations = schema.Migrations ?? throw new InvalidOperationException("The migration list is missing.");
            var byVersion = new Dictionary<int, IDataMigration<TData>>();
            foreach (var migration in migrations) {
                if (migration == null || migration.FromVersion < 0 || migration.FromVersion >= currentVersion ||
                    migration.ToVersion != migration.FromVersion + 1) {
                    throw new InvalidOperationException("Each migration must advance one version within the schema range.");
                }

                if (!byVersion.TryAdd(migration.FromVersion, migration)) {
                    throw new InvalidOperationException($"Migration from version {migration.FromVersion} is duplicated.");
                }
            }

            for (var version = sourceVersion; version < currentVersion; version++) {
                if (!byVersion.ContainsKey(version)) {
                    throw new InvalidOperationException($"Migration from version {version} is not registered.");
                }
            }

            for (var version = sourceVersion; version < currentVersion; version++) {
                byVersion[version].Migrate(data);
            }

            migratedVersion = currentVersion;
            return sourceVersion != currentVersion;
        }
    }
}
