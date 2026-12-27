using GameFramework;
using GameFramework.UISystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SampleGame.Battle.View.HudStyle;

namespace SampleGame.Battle.View {
    /// <summary>
    /// プレイヤーと中継機の耐久値、被弾演出を表示する
    /// </summary>
    public sealed class HealthUIView : UIView {
        [SerializeField]
        private TMP_Text _armor;
        [SerializeField]
        private TMP_Text _integrity;
        [SerializeField]
        private Image _armorFill;
        [SerializeField]
        private Image _integrityFill;
        [SerializeField]
        private GameObject _damage;

        private int _previousArmor;
        private int _previousIntegrity;
        private float _damageUntil;

        /// <summary>
        /// 計器を防衛戦の表示値に接続する
        /// </summary>
        /// <param name="viewModel">防衛戦の表示値</param>
        /// <param name="scope">画面の有効期間</param>
        public void Bind(IHudViewModel viewModel, IScope scope) {
            viewModel.Health.Subscribe(value => {
                if (value.Maximum > 0) {
                    ShowHealth(value.Armor, value.Maximum, value.Integrity);
                }
            }).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void UpdateInternal(float deltaTime) {
            base.UpdateInternal(deltaTime);
            _damage.SetActive(_damageUntil > Time.time);
            var shock = Mathf.Clamp01((_damageUntil - Time.time) / 0.32f);
            _damage.transform.localScale = new Vector3(1.0f, 1.0f - 0.035f * shock, 1.0f);
            _armor.rectTransform.localScale = Vector3.one * (1.0f + 0.12f * shock);
        }

        /// <summary>
        /// 耐久値と被弾警告を更新する
        /// </summary>
        /// <param name="armor">装甲値</param>
        /// <param name="maximum">最大装甲値</param>
        /// <param name="integrity">中継機の耐久率</param>
        private void ShowHealth(int armor, int maximum, int integrity) {
            if (_previousArmor > armor || _previousIntegrity > integrity) {
                _damageUntil = Time.time + 0.32f;
            }

            _previousArmor = armor;
            _previousIntegrity = integrity;
            _armor.SetText("{0} / {1}", (float)armor, maximum);
            _integrity.SetText("{0} %", integrity);
            SetFill(_armorFill, (float)armor / maximum);
            SetFill(_integrityFill, integrity * 0.01f);
            _armorFill.color = armor <= maximum * 0.25f ? Red : Color.white;
            _integrityFill.color = integrity <= 25 ? Red : Blue;
        }
    }
}
