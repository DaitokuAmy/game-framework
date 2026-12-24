using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// 出撃画面のベーススクリーン
    /// </summary>
    public class SortieBaseUIScreen : AnimatableUIScreen {
        [SerializeField, Tooltip("戻るボタン")]
        private ButtonUIView _backButtonView;
        
        private readonly ObservableEvent _clickedBackButtonEvent = new();

        /// <summary>戻るボタン押下通知</summary>
        public IReadOnlyObservableEvent ClickedBackButtonEvent => _clickedBackButtonEvent;

        /// <summary>
        /// 戻るボタンの表示状態設定
        /// </summary>
        public void SetVisibleBackButton(bool visible) {
            _backButtonView.gameObject.SetActive(visible);
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            _backButtonView.ClickedSubject.TakeUntil(scope).Subscribe(_ => _clickedBackButtonEvent.Invoke());
        }
    }
}
