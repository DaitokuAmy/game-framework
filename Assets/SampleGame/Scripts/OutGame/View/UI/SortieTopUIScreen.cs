using System.Linq;
using GameFramework.UISystem;
using R3;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// 出撃画面のTop部分
    /// </summary>
    public class SortieTopUIScreen : AnimatableUIScreen {
        [SerializeField, Tooltip("項目のButtonViewリスト")]
        private ButtonUIView[] _buttonViews;

        /// <summary>選択通知</summary>
        public Observable<int> SelectedIndexSubject => _buttonViews
            .Select((x, i) => x.ClickedSubject.Select(_ => i))
            .Merge();

        /// <summary>
        /// 最初の操作項目へキーボードフォーカスを移す
        /// </summary>
        public void FocusFirstItem() => _buttonViews[0].GetComponentInChildren<Button>().Select();
    }
}
