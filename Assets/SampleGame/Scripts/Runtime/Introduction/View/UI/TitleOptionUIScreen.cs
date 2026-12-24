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
        
        /// <summary>戻るボタン押下通知</summary>
        public Observable<Unit> ClickedBackButtonSubject => _backButtonView.ClickedSubject;

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            base.InitializeInternal(scope);
            DefaultFocus = _backButtonView.GetComponentInChildren<Button>(true);
        }
    }
}
