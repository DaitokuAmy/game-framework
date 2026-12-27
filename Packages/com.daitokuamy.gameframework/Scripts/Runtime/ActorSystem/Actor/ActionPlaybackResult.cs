namespace GameFramework.ActorSystem {
    /// <summary>
    /// アクション表示が終了した理由
    /// </summary>
    public enum ActionPlaybackResult {
        /// <summary>自然に完了</summary>
        Completed,
        /// <summary>次のアクションに差し替え</summary>
        Replaced,
        /// <summary>Playerからキャンセル</summary>
        Canceled,
        /// <summary>Playerを破棄</summary>
        Disposed,
    }
}
