using System.Collections.Generic;

namespace GameFramework {
    /// <summary>
    /// データの現在SchemaバージョンとMigration一覧を提供する契約
    /// </summary>
    /// <typeparam name="TData">対象のデータ型</typeparam>
    public interface IDataSchema<in TData> {
        /// <summary>現在のSchemaバージョン</summary>
        int CurrentVersion { get; }
        /// <summary>Migration一覧</summary>
        IReadOnlyList<IDataMigration<TData>> Migrations { get; }
    }
}
