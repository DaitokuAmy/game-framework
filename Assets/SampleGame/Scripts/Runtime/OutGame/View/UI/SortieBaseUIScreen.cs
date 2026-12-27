using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGameEngine;
using TMPro;
using UnityEngine;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// 出撃画面のベーススクリーン
    /// </summary>
    public class SortieBaseUIScreen : AnimatableUIScreen {
        [SerializeField, Tooltip("戻るボタン")]
        private ButtonUIView _backButtonView;
        [SerializeField, Tooltip("主兵装")]
        private TMP_Text _weapon;
        [SerializeField, Tooltip("装甲")]
        private TMP_Text _armor;
        [SerializeField, Tooltip("装弾数")]
        private TMP_Text _magazine;
        [SerializeField, Tooltip("威力")]
        private TMP_Text _power;
        
        private readonly ObservableEvent _clickedBackButtonEvent = new();

        /// <summary>戻るボタン押下通知</summary>
        public IReadOnlyObservableEvent ClickedBackButtonEvent => _clickedBackButtonEvent;

        /// <summary>
        /// 戻るボタンの表示状態設定
        /// </summary>
        public void SetVisibleBackButton(bool visible) {
            _backButtonView.gameObject.SetActive(visible);
        }

        /// <summary>
        /// 兵科選択によって切り替わる装備を表示する
        /// </summary>
        /// <param name="weapon">主兵装</param>
        /// <param name="armor">装甲</param>
        /// <param name="magazine">装弾数</param>
        /// <param name="power">威力</param>
        public void ShowEquipment(string weapon, int armor, int magazine, int power) {
            _weapon.text = weapon;
            _armor.text = $"ARMOR　{armor}";
            _magazine.text = $"装弾数　{magazine}";
            _power.text = $"威力　{power}";
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            _backButtonView.ClickedSubject.TakeUntil(scope).Subscribe(_ => _clickedBackButtonEvent.Invoke());
        }
    }
}
