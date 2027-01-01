namespace GameFramework.NavigationSystem {
    /// <summary>
    /// 先読みで保持するライフサイクルの段階
    /// </summary>
    public enum NavNodeWarmUpLevel {
        /// <summary>ロード済み状態を保持する</summary>
        Loaded,
        /// <summary>初期化済み状態を保持する</summary>
        Initialized
    }
}
