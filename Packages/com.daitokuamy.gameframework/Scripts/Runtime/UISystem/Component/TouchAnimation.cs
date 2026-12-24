using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameFramework.UISystem {
    /// <summary>
    /// RectTransformのタッチに付与するアニメーション基底
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public abstract class TouchAnimation : MonoBehaviour, IPointerDownHandler, IPointerUpHandler {
        [SerializeField, Tooltip("制御対象のRectTransform")]
        private RectTransform _target;
        [SerializeField, Tooltip("更新タイプ")]
        private UpdateType _updateType = UpdateType.LateUpdate;
        [SerializeField, Tooltip("判定時にRaycast判定を貫通させるか")]
        private bool _passRaycast = false;
        [SerializeField, Tooltip("指定したSelectableの操作可否に従う")]
        private Selectable _interactableTarget;

        [Header("アニメーション")]
        [SerializeField, Tooltip("TouchDown時のアニメーション時間")]
        private float _downDuration = 0.1f;
        [SerializeField, Tooltip("TouchUp時のアニメーション時間")]
        private float _upDuration = 0.1f;

        private float _timer;
        private bool _isDown;

        /// <summary>TimeScale</summary>
        public float TimeScale { get; set; } = 1.0f;
        /// <summary>TouchDown時間</summary>
        public float DownDuration {
            get => _downDuration;
            set => _downDuration = value;
        }
        /// <summary>TouchUp時間</summary>
        public float UpDuration {
            get => _upDuration;
            set => _upDuration = value;
        }
        /// <summary>制御対象のボタン</summary>
        public RectTransform Target {
            get {
                if (_target == null) {
                    _target = (RectTransform)transform;
                }

                return _target;
            }
        }
        /// <summary>更新タイプ</summary>
        public UpdateType UpdateType {
            get => _updateType;
            set => _updateType = value;
        }

        private bool CanAnimate => _interactableTarget == null ||
            (_interactableTarget.isActiveAndEnabled && _interactableTarget.IsInteractable());

        /// <inheritdoc/>
        void IPointerDownHandler.OnPointerDown(PointerEventData eventData) {
            if (CanAnimate) {
                _timer = _downDuration;
                _isDown = true;
            }
            if (_passRaycast) {
                EventSystemUtils.PassEvent(eventData, ExecuteEvents.pointerDownHandler);
            }
        }

        /// <inheritdoc/>
        void IPointerUpHandler.OnPointerUp(PointerEventData eventData) {
            if (CanAnimate) {
                _timer = _upDuration;
                _isDown = false;
            }
            if (_passRaycast) {
                EventSystemUtils.PassEvent(eventData, ExecuteEvents.pointerUpHandler);
            }
        }

        /// <summary>
        /// アニメーションの適用
        /// </summary>
        /// <param name="isDown">TouchDown中か</param>
        /// <param name="ratio">補間割合</param>
        protected abstract void ApplyAnimation(bool isDown, float ratio);

        /// <summary>
        /// 手動更新
        /// </summary>
        public void ManualUpdate(float deltaTime) {
            if (_updateType == UpdateType.Manual) {
                deltaTime *= TimeScale;
                UpdateInternal(deltaTime);
            }
        }

        /// <summary>
        /// 更新処理
        /// </summary>
        private void Update() {
            if (_updateType == UpdateType.Update) {
                var deltaTime = Time.deltaTime * TimeScale;
                UpdateInternal(deltaTime);
            }
        }

        /// <summary>
        /// 後更新処理
        /// </summary>
        private void LateUpdate() {
            if (_updateType == UpdateType.LateUpdate) {
                var deltaTime = Time.deltaTime * TimeScale;
                UpdateInternal(deltaTime);
            }
        }

        /// <summary>
        /// アクティブ時処理
        /// </summary>
        private void OnEnable() {
            // 再生中のアニメーションがあれば完結させる
            if (_timer > 0.0f) {
                _timer = 0.0f;
            }
        }

        /// <summary>非アクティブ化時に押下演出を解除する</summary>
        protected virtual void OnDisable() {
            ResetAnimation();
        }

        /// <summary>再生中の演出を終了して解放時の見た目へ戻す</summary>
        private void ResetAnimation() {
            if (!_isDown && _timer < 0.0f) {
                return;
            }

            _isDown = false;
            _timer = -1.0f;
            ApplyAnimation(false, 1.0f);
        }

        /// <summary>
        /// 更新処理
        /// </summary>
        private void UpdateInternal(float deltaTime) {
            if (!CanAnimate) {
                ResetAnimation();
                return;
            }

            if (_timer >= 0.0f) {
                var ratio = _timer > float.Epsilon ? deltaTime / _timer : 1.0f;
                ratio = Mathf.Clamp01(ratio);
                ApplyAnimation(_isDown, ratio);

                if (_timer > 0.0f && _timer <= deltaTime) {
                    _timer = 0.0f;
                }
                else {
                    _timer -= deltaTime;
                }
            }
        }
    }
}
