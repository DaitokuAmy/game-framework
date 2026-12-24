namespace GameFramework {
    /// <summary>
    /// Storage がモデルに割り当てる ID の契約
    /// </summary>
    /// <typeparam name="TKey">モデルの ID の型</typeparam>
    public interface IIdModel<TKey> {
        /// <summary>モデルの ID</summary>
        TKey Id { get; }

        /// <summary>
        /// モデルに ID を設定する
        /// </summary>
        /// <param name="id">モデルに割り当てる ID</param>
        void SetId(TKey id);
    }
}
