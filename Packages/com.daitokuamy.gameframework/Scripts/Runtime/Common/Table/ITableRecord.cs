namespace GameFramework {
    /// <summary>
    /// ID によって識別されるテーブルレコード
    /// </summary>
    public interface ITableRecord<out TKey> {
        /// <summary>レコードの ID</summary>
        TKey Id { get; }
    }
}
