using System;

namespace SampleGame.Presentation {
    /// <summary>
    /// 画面の背面に共有の暗幕を表示する
    /// </summary>
    public interface IBackdropService {
        /// <summary>
        /// 指定の Canvas の直下に暗幕を表示する
        /// </summary>
        /// <param name="sortingOrder">暗幕を使う Canvas の描画順</param>
        /// <returns>破棄すると表示要求を解除するハンドル</returns>
        IDisposable ShowBehind(int sortingOrder);
        /// <summary>
        /// 描画順が変化する Canvas の直下に暗幕を表示
        /// </summary>
        /// <param name="getSortingOrder">暗幕を使う Canvas の現在の描画順を取得する処理</param>
        /// <returns>破棄すると表示要求を解除するハンドル</returns>
        IDisposable ShowBehind(Func<int> getSortingOrder);
    }
}
