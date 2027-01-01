namespace SampleGame.Application {
    /// <summary>
    /// 出撃要求の完了状態
    /// </summary>
    public enum BattleEntryResult {
        /// <summary>戦闘を開始した</summary>
        Started,
        /// <summary>読込に失敗し出撃準備に戻った</summary>
        ReturnedToTop,
        /// <summary>ゲーム終了に伴い取り消された</summary>
        Canceled,
        /// <summary>出撃準備への復帰にも失敗した</summary>
        RecoveryFailed
    }
}
