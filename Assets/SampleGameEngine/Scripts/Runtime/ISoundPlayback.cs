namespace SampleGameEngine {
    /// <summary>
    /// View に公開する効果音の再生契約
    /// </summary>
    public interface ISoundPlayback {
        /// <summary>
        /// 登録済みの効果音を一度再生する
        /// </summary>
        /// <param name="sheetName">キューシート名</param>
        /// <param name="cueName">キュー名</param>
        void PlayOneShot(string sheetName, string cueName);
    }
}
