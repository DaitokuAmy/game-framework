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

        private readonly ObservableEvent<int> _selectedIndexEvent = new();
        private readonly ObservableEvent _clickedCloseButtonEvent = new();

        /// <summary>選択通知</summary>
        public IReadOnlyObservableEvent<int> SelectedIndexEvent => _selectedIndexEvent;
        
        /// <summary>難易度選択 Canvas の描画順</summary>
        public int SortingOrder => GetComponent<Canvas>().sortingOrder;

        /// <summary>閉じる通知</summary>
        public IReadOnlyObservableEvent ClickedCloseButtonEvent => _clickedCloseButtonEvent;

        /// <summary>
        /// 最初の難易度を初期選択先にする
        /// </summary>
        public void SetDefaultItemFocus() {
            DefaultFocus = _buttonViews[0].GetComponentInChildren<Button>(true);
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            for (var i = 0; i < _buttonViews.Length; i++) {
                var index = i;
                _buttonViews[i].ClickedSubject.TakeUntil(scope).Subscribe(_ => _selectedIndexEvent.Invoke(index));
            }

            _closeButtonView.ClickedSubject.TakeUntil(scope).Subscribe(_ => _clickedCloseButtonEvent.Invoke());
        }
    }
}
