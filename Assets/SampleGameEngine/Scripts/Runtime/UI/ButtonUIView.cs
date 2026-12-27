using System;
using GameFramework;
using GameFramework.UISystem;
using R3;
using R3.Triggers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGameEngine {
    /// <summary>
    /// ボタン用のUIView
    /// </summary>
    public class ButtonUIView : UIView {
        [Header("シリアライズ")]
        [SerializeField, Tooltip("押下判定用ボタン")]
        private Button _button;
        [SerializeField, Tooltip("表示用テキスト")]
        private TextMeshProUGUI _text;
        [SerializeField, Tooltip("操作可否をUnityのButtonにも反映する")]
        private bool _applyInteractableToButton = true;
        [SerializeField, Tooltip("操作不可時の表示や演出")]
        private ButtonDisabledEffect[] _disabledEffects = Array.Empty<ButtonDisabledEffect>();
        
        [Header("効果音")]
        [SerializeField, Tooltip("押下音のキューシート名")]
        private string _clickSoundSheetName;
        [SerializeField, Tooltip("押下音のキュー名")]
        private string _clickSoundCueName;

        [Header("アニメーション")]
        [SerializeField, Tooltip("タッチ時アニメーション")]
        private TouchAnimation _touchAnimation;
        
        [Header("色")]
        [SerializeField, Tooltip("色一括変更用グループ")]
        private ColorGroup _colorGroup;
        [SerializeField, Tooltip("無効状態に反映する色")]
        private Color _disableColor;
        [SerializeField, Tooltip("無効状態の時にONにするオブジェクトリスト")]
        private GameObject[] _disableObjects;

        private bool _disableStatus;
        private bool? _interactableOverride;
        private bool? _effectsDisabled;

        /// <summary>ボタン押下通知</summary>
        public Observable<Unit> ClickedSubject => _button.OnClickAsObservable().Where(_ => CanClick);
        /// <summary>表示テキスト</summary>
        public string Text {
            get => _text != null ? _text.text : "";
            set {
                if (_text != null) {
                    _text.text = value;
                }
            }
        }
        /// <summary>操作可能か</summary>
        public bool Interactable {
            get => _interactableOverride ?? (_button != null && _button.interactable);
            set {
                if (_applyInteractableToButton) {
                    if (_button != null) {
                        _button.interactable = value;
                    }
                }
                else {
                    _interactableOverride = value;
                }

                RefreshDisabledEffects();
            }
        }
        /// <summary>無効状態</summary>
        public bool DisableStatus {
            get => _disableStatus;
            set {
                if (value == _disableStatus) {
                    return;
                }
                
                SetDisableStatus(value);
            }
        }

        /// <summary>操作可能なボタンのクリック通知</summary>
        public event Action ClickedEvent;

        /// <summary>現在クリックを受け付けるか</summary>
        private bool CanClick => _button != null && _button.isActiveAndEnabled && _button.IsInteractable() && Interactable;

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            if (_touchAnimation != null) {
                _touchAnimation.UpdateType = UpdateType.Manual;
            }

            SetDisableStatus(_disableStatus);
            if (_button != null) {
                _button.onClick.AddListener(OnClicked);
                _button.OnPointerEnterAsObservable()
                    .Where(_ => CanClick && _button.navigation.mode != Navigation.Mode.None)
                    .Subscribe(_ => _button.Select())
                    .RegisterTo(scope);
            }

            RefreshDisabledEffects();
        }

        /// <summary>
        /// 後更新処理
        /// </summary>
        protected override void LateUpdateInternal(float deltaTime) {
            RefreshDisabledEffects();
            if (_touchAnimation != null) {
                _touchAnimation.ManualUpdate(deltaTime);
            }
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            if (_button != null) {
                _button.onClick.RemoveListener(OnClicked);
            }

            if (_effectsDisabled == true) {
                SetDisabledEffects(false);
            }
        }

        /// <summary>操作可否の変化を登録済みの演出に反映する</summary>
        private void RefreshDisabledEffects() {
            var disabled = !CanClick;
            if (_effectsDisabled != disabled) {
                SetDisabledEffects(disabled);
            }
        }

        /// <summary>登録済みの演出を適用または解除する</summary>
        /// <param name="disabled">操作不可時の演出を適用するか</param>
        private void SetDisabledEffects(bool disabled) {
            _effectsDisabled = disabled;
            for (var i = 0; i < _disabledEffects.Length; i++) {
                var index = disabled ? i : _disabledEffects.Length - 1 - i;
                var effect = _disabledEffects[index];
                if (effect != null) {
                    effect.SetDisabled(disabled);
                }
            }
        }

        /// <summary>操作可能なときにクリックを通知する</summary>
        private void OnClicked() {
            if (CanClick) {
                Sound.PlayOneShot(_clickSoundSheetName, _clickSoundCueName);
                ClickedEvent?.Invoke();
            }
        }

        /// <summary>
        /// 非アクティブ状態の反映
        /// </summary>
        private void SetDisableStatus(bool status) {
            _disableStatus = status;

            if (_colorGroup != null) {
                if (_disableStatus) {
                    _colorGroup.Color = _disableColor;
                }
                else {
                    _colorGroup.Color = Color.white;
                }
            }

            if (_disableObjects != null) {
                foreach (var obj in _disableObjects) {
                    if (obj == null) {
                        continue;
                    }
                    
                    obj.SetActive(_disableStatus);
                }
            }
        }
    }
}
