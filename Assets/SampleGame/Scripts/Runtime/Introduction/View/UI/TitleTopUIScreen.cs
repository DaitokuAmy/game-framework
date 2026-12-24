using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.Introduction.View {
    /// <summary>
    /// TitleTop
    /// </summary>
    public class TitleTopUIScreen : AnimatableUIScreen {
        [SerializeField, Tooltip("開始用ボタン")]
        private ButtonUIView _startButtonView;
        [SerializeField, Tooltip("オプションボタン")]
        private ButtonUIView _optionButtonView;

        private readonly ObservableEvent _clickedStartButtonEvent = new();
        private readonly ObservableEvent _clickedOptionButtonEvent = new();

        /// <summary>開始ボタン押下時通知</summary>
        public IReadOnlyObservableEvent ClickedStartButtonEvent => _clickedStartButtonEvent;
        /// <summary>オプションボタン押下通知</summary>
        public IReadOnlyObservableEvent ClickedOptionButtonEvent => _clickedOptionButtonEvent;

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            base.InitializeInternal(scope);
            DefaultFocus = _startButtonView.GetComponentInChildren<Button>(true);
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            _startButtonView.ClickedSubject.TakeUntil(scope).Subscribe(_ => _clickedStartButtonEvent.Invoke());

            _optionButtonView.ClickedSubject.TakeUntil(scope).Subscribe(_ => _clickedOptionButtonEvent.Invoke());
        }
    }
}
