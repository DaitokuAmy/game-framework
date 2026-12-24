namespace GameFramework {
    /// <summary>ローカルセーブの読み込み結果とデータ</summary>
    /// <typeparam name="T">読み込むデータの型</typeparam>
    public readonly struct LocalSaveLoadResult<T> {
        /// <summary>読み込み結果</summary>
        public LocalSaveLoadStatus Status { get; }
        /// <summary>読み込んだデータ。失敗時は型の既定値</summary>
        public T Data { get; }

        /// <summary>読み込み結果を作成する</summary>
        /// <param name="status">読み込み結果</param>
        /// <param name="data">読み込んだデータ</param>
        internal LocalSaveLoadResult(LocalSaveLoadStatus status, T data) {
            Status = status;
            Data = data;
        }
    }
}
