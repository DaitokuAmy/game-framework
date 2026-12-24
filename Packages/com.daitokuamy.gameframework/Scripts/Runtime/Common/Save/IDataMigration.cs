namespace GameFramework {
    /// <summary>
    /// データを次のSchemaバージョンへ移行する契約
    /// </summary>
    /// <typeparam name="TData">移行対象のデータ型</typeparam>
    public interface IDataMigration<in TData> {
        /// <summary>移行元のSchemaバージョン</summary>
        int FromVersion { get; }
        /// <summary>移行先のSchemaバージョン</summary>
        int ToVersion { get; }

        /// <summary>
        /// データを移行する
        /// </summary>
        /// <param name="data">移行対象のデータ</param>
        void Migrate(TData data);
    }
}
