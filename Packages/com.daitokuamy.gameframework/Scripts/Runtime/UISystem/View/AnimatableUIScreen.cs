using System.Collections;
using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// Animation機能付きのUIScreen
    /// </summary>
    public class AnimatableUIScreen : UIScreen {
        [Header("アニメーション")]
        [SerializeField, Tooltip("開くアニメーション")]
        private UIAnimationComponent _openAnimation;
        [SerializeField, Tooltip("閉じるアニメーション")]
        private UIAnimationComponent _closeAnimation;
        [SerializeField, Tooltip("戻りアニメーション(未指定ならCloseが使用される)")]
        private UIAnimationComponent _backAnimation;

        private UIAnimationPlayer _animationPlayer;
        private UIAnimationPlayer.Handle _openAnimationHandle;
        private UIAnimationPlayer.Handle _closeAnimationHandle;

        /// <summary>アニメーションプレイヤー</summary>
        protected UIAnimationPlayer AnimationPlayer => _animationPlayer;

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            base.InitializeInternal(scope);
            _animationPlayer = new UIAnimationPlayer().RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void LateUpdateInternal(float deltaTime) {
            base.LateUpdateInternal(deltaTime);
            _animationPlayer.Update(deltaTime);
        }

        /// <inheritdoc/>
        protected override void PreOpen(TransitionDirection transitionDirection, bool immediate) {
            base.PreOpen(transitionDirection, immediate);
            _openAnimationHandle = immediate ? UIAnimationPlayer.Handle.Empty : _animationPlayer.Play(_openAnimation);
        }

        /// <inheritdoc/>
        protected override IEnumerator OpenRoutine(TransitionDirection transitionDirection, IScope cancelScope) {
            yield return base.OpenRoutine(transitionDirection, cancelScope);
            yield return _openAnimationHandle;
        }

        /// <inheritdoc/>
        protected override void PostOpen(TransitionDirection transitionDirection, bool immediate) {
            base.PostOpen(transitionDirection, immediate);
            _animationPlayer.Skip(_openAnimation);
        }

        /// <inheritdoc/>
        protected override void PreClose(TransitionDirection transitionDirection, bool immediate) {
            base.PreClose(transitionDirection, immediate);
            _closeAnimationHandle = immediate
                ? UIAnimationPlayer.Handle.Empty
                : _animationPlayer.Play(GetCloseAnimation(transitionDirection));
        }

        /// <inheritdoc/>
        protected override IEnumerator CloseRoutine(TransitionDirection transitionDirection, IScope cancelScope) {
            yield return base.CloseRoutine(transitionDirection, cancelScope);
            yield return _closeAnimationHandle;
        }

        /// <inheritdoc/>
        protected override void PostClose(TransitionDirection transitionDirection, bool immediate) {
            base.PostClose(transitionDirection, immediate);
            _animationPlayer.Skip(GetCloseAnimation(transitionDirection));
        }

        /// <summary>
        /// CloseAnimationの取得
        /// </summary>
        private IUIAnimation GetCloseAnimation(TransitionDirection transitionDirection) {
            var closeAnimation = _closeAnimation;
            if (transitionDirection == TransitionDirection.Back) {
                if (_backAnimation != null) {
                    closeAnimation = _backAnimation;
                }
            }

            return closeAnimation;
        }
    }
}