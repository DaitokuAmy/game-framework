using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.Introduction.View {
    /// <summary>
    /// TitleOption
    /// </summary>
    public class TitleOptionUIScreen : AnimatableUIScreen {
        [SerializeField, Tooltip("戻るボタン")]
        private ButtonUIView _backButtonView;
        
        private readonly ObservableEvent _clickedBackButtonEvent = new();

        /// <summary>戻るボタン押下通知</summary>
        public IReadOnlyObservableEvent ClickedBackButtonEvent => _clickedBackButtonEvent;

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            base.InitializeInternal(scope);
            DefaultFocus = _backButtonView.GetComponentInChildren<Button>(true);
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            _backButtonView.ClickedSubject.TakeUntil(scope).Subscribe(_ => _clickedBackButtonEvent.Invoke());
        }
    }
}
