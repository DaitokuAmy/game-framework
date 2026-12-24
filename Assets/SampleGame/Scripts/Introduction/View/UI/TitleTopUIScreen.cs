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

        /// <summary>開始ボタン押下時通知</summary>
        public Observable<Unit> ClickedStartButtonSubject => _startButtonView.ClickedSubject;
        /// <summary>オプションボタン押下通知</summary>
        public Observable<Unit> ClickedOptionButtonSubject => _optionButtonView.ClickedSubject;

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            base.InitializeInternal(scope);
            DefaultFocus = _startButtonView.GetComponentInChildren<Button>(true);
        }
    }
}
