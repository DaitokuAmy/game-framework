using System;

namespace SampleGame.OutGame.Infrastructure {
    /// <summary>
    /// OutGame のユーザー入力を通知する
    /// </summary>
    public interface IUserInputSource {
        /// <summary>戻る入力の通知</summary>
        event Action BackRequested;

        /// <summary>
        /// 入力を有効にする
        /// </summary>
        void Enable();

        /// <summary>
        /// 入力を無効にする
        /// </summary>
        void Disable();
    }
}
