using GameFramework;
using GameFramework.UISystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SampleGame.Battle.View.HudStyle;

namespace SampleGame.Battle.View {
    /// <summary>
    /// 残弾、装填とパルスの再使用時間を表示する
    /// </summary>
    public sealed class WeaponStatusUIView : UIView {
        [SerializeField]
        private TMP_Text _weapon;
        [SerializeField]
        private TMP_Text _ammo;
        [SerializeField]
        private TMP_Text _capacity;
        [SerializeField]
        private TMP_Text _reload;
        [SerializeField]
        private TMP_Text _pulse;
        [SerializeField]
        private Image _ammoFill;
        [SerializeField]
        private Image _pulseFill;

        private bool _reloading;
        private float _loadedUntil;

        /// <summary>
        /// 計器を防衛戦の表示値に接続する
        /// </summary>
        /// <param name="viewModel">防衛戦の表示値</param>
        /// <param name="scope">画面の有効期間</param>
        public void Bind(IHudViewModel viewModel, IScope scope) {
            viewModel.Weapon.Subscribe(value => {
                if (value.Capacity > 0) {
                    ShowWeapon(value.Name, value.Ammo, value.Capacity, value.Reload, value.Duration, value.Pulse,
                        value.Laser, value.RequiresRelease);
                }
            }).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void UpdateInternal(float deltaTime) {
            base.UpdateInternal(deltaTime);
            var loaded = Mathf.Clamp01((_loadedUntil - Time.time) / 0.32f);
            _ammo.rectTransform.localScale = Vector3.one * (1.0f + loaded * 0.18f);
            _ammo.color = _reloading ? Amber : Color.Lerp(Color.white, Blue, loaded);
        }

        /// <summary>
        /// 装填中は残弾ゲージを装填進捗に切り替える
        /// </summary>
        /// <param name="weapon">主武器名</param>
        /// <param name="ammo">残弾数</param>
        /// <param name="capacity">弾倉の容量</param>
        /// <param name="reload">装填の残り秒数</param>
        /// <param name="duration">装填時間</param>
        /// <param name="pulse">パルスの再使用までの秒数</param>
        /// <param name="laser">エネルギー残量を百分率で表示するか</param>
        /// <param name="requiresRelease">押し直しを案内するか</param>
        private void ShowWeapon(string weapon, int ammo, int capacity, float reload, float duration, float pulse,
            bool laser, bool requiresRelease) {
            _weapon.text = weapon;
            _ammo.SetText("{0:00}", ammo);
            if (laser) {
                _capacity.text = "% EN";
            }
            else {
                _capacity.SetText("/ {0:00}", capacity);
            }
            if (reload > 0.0f) {
                _reload.SetText("装填中    {0:1} s", reload);
            }
            else {
                _reload.text = requiresRelease ? "発射を押し直す" : ammo < capacity ? "リロード   R / X" : string.Empty;
            }

            SetFill(_ammoFill, reload > 0.0f ? 1.0f - reload / duration : (float)ammo / capacity);
            _ammoFill.color = reload > 0.0f ? Amber : Color.white;
            if (_reloading && reload <= 0.0f) {
                _loadedUntil = Time.time + 0.32f;
            }

            _reloading = reload > 0.0f;
            SetFill(_pulseFill, 1.0f - pulse / 9.0f);
            if (pulse > 0.0f) {
                _pulse.SetText("再使用   {0:1} s", pulse);
            }
            else {
                _pulse.text = "パルス   右クリック / LT";
            }
        }
    }
}
