using System.Linq;
using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.EventSystems;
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
        /// 難易度へフォーカスし、閉じると選択元へ戻す
        /// </summary>
        /// <param name="scope">難易度選択画面がアクティブな期間のスコープ</param>
        public void FocusFirstItem(IScope scope) {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) {
                return;
            }

            var previous = eventSystem.currentSelectedGameObject;
            _buttonViews[0].GetComponentInChildren<Button>().Select();
            scope.ExpiredEvent += () => {
                if (eventSystem != null && previous != null && previous.activeInHierarchy) {
                    eventSystem.SetSelectedGameObject(previous);
                }
            };
        }
    }
}
