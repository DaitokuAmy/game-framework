namespace GameFramework {
    /// <summary>ローカルセーブの読み込み結果</summary>
    public enum LocalSaveLoadStatus {
        /// <summary>保存ファイルが存在しない</summary>
        NotFound,
        /// <summary>読み込み成功</summary>
        Success,
        /// <summary>保存データのデシリアライズに失敗した</summary>
        DeserializeFailed,
        /// <summary>保存ファイルの復号に失敗した</summary>
        DecryptFailed
    }
}
