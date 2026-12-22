using Cysharp.Threading.Tasks;

namespace SampleGame.Main.Presentation {
    /// <summary>
    /// 常駐ローディング画面の表示と非表示を要求する
    /// </summary>
    public interface ILoadingScreenService {
        /// <summary>ローディング画面を表示できるか</summary>
        bool IsLoaded { get; }

        /// <summary>
        /// ローディング画面を開き、表示完了を待つ
        /// </summary>
        UniTask ShowAsync();

        /// <summary>
        /// ローディング画面を閉じ、非表示完了を待つ
        /// </summary>
        /// <param name="immediate">閉じる演出を省略するか</param>
        UniTask HideAsync(bool immediate = false);
    }
}
