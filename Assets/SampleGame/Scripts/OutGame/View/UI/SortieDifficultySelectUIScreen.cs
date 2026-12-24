using System.Linq;
using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// 出撃画面の難易度選択選択部分
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class SortieDifficultySelectUIScreen : AnimatableUIScreen {
        [SerializeField, Tooltip("閉じるボタンView")]
        private ButtonUIView _closeButtonView;
        
        [SerializeField, Tooltip("項目のButtonViewリスト")]
        private ButtonUIView[] _buttonViews;

        /// <summary>選択通知</summary>
        public Observable<int> SelectedIndexSubject => _buttonViews
            .Select((x, i) => x.ClickedSubject.Select(_ => i))
            .Merge();
        
        /// <summary>難易度選択 Canvas の描画順</summary>
        public int SortingOrder => GetComponent<Canvas>().sortingOrder;

        /// <summary>閉じる通知</summary>
        public Observable<Unit> ClickedCloseButtonSubject => _closeButtonView.ClickedSubject;

        /// <summary>
        /// 最初の難易度を初期選択先にする
        /// </summary>
        public void SetDefaultItemFocus() {
            DefaultFocus = _buttonViews[0].GetComponentInChildren<Button>(true);
        }
    }
}
