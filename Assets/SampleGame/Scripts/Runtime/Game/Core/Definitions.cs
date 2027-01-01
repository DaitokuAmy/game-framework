namespace SampleGame.Game.Core {
    /// <summary>
    /// 兵装保存の完了状態
    /// </summary>
    public enum SaveOutcome {
        /// <summary>置換完了</summary>
        Succeeded,
        /// <summary>置換前に取消</summary>
        Canceled,
        /// <summary>保存失敗</summary>
        Failed
    }

    /// <summary>
    /// 兵装ファイルの読み込み結果
    /// </summary>
    public enum LoadStatus {
        /// <summary>新規開始</summary>
        Missing,
        /// <summary>読み込み済み</summary>
        Loaded,
        /// <summary>読み取り不能</summary>
        Unreadable
    }
}
