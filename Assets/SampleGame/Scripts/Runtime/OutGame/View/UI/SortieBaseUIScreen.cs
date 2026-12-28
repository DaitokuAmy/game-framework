using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGameEngine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
        [SerializeField, Tooltip("確定兵科の全身像")]
        private RawImage _character;
        [SerializeField, Tooltip("兵科順の装備付き全身像")]
        private Texture2D[] _previews;
        [SerializeField, Tooltip("確定兵装の要約パネル")]
        private GameObject _equipmentSummary;
        
        private readonly ObservableEvent _clickedBackButtonEvent = new();
        private bool _useCharacterFallback;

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
        /// <param name="role">確定兵科の表示キー</param>
        /// <param name="weapon">主兵装</param>
        /// <param name="armor">装甲</param>
        /// <param name="capacity">装弾数またはエネルギー容量の表示</param>
        /// <param name="power">一発または一秒あたりの威力の表示</param>
        public void ShowEquipment(SortieRoleKey? role, string weapon, int armor, string capacity, string power) {
            _character.texture = role.HasValue ? _previews[(int)role.Value] : null;
            _character.enabled = _useCharacterFallback && _character.texture != null;
            _weapon.text = weapon;
            _armor.text = role.HasValue ? $"ARMOR　{armor}" : string.Empty;
            _magazine.text = capacity;
            _power.text = power;
        }

        /// <summary>
        /// 画面に合わせて確定兵装の要約を表示する
        /// </summary>
        /// <param name="visible">パネルを表示するか</param>
        public void SetEquipmentSummaryVisible(bool visible) => _equipmentSummary.SetActive(visible);

        /// <summary>
        /// 3D が使えない間に確定兵科の静止画を表示する
        /// </summary>
        /// <param name="visible">静止画を表示するか</param>
        public void SetCharacterFallback(bool visible) {
            _useCharacterFallback = visible;
            _character.enabled = visible && _character.texture != null;
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            _backButtonView.ClickedSubject.TakeUntil(scope).Subscribe(_ => _clickedBackButtonEvent.Invoke());
        }
    }
}
