namespace GameFramework {
    /// <summary>
    /// JSON をテーブルに読み込むための Editor 向け契約
    /// </summary>
    internal interface IJsonTableData {
        /// <summary>
        /// JSON のレコードを検証してテーブルに設定する
        /// </summary>
        /// <param name="json">テーブルの JSON</param>
        /// <param name="error">失敗した理由</param>
        bool TryReadJson(string json, out string error);
    }
}
