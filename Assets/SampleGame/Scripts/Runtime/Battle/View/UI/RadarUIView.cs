using System.Collections.Generic;
using GameFramework;
using GameFramework.UISystem;
using UnityEngine;
using UnityEngine.UI;
using static SampleGame.Battle.View.HudStyle;

namespace SampleGame.Battle.View {
    /// <summary>
    /// レーダー、攻撃予告と照準の命中演出を表示する
    /// </summary>
    public sealed class RadarUIView : UIView {
        [SerializeField]
        private Image _bossFill;
        [SerializeField]
        private Image _contact;
        [SerializeField]
        private GameObject _warning;
        [SerializeField]
        private GameObject _hitMarker;
        [SerializeField]
        private RectTransform _radar;

        private readonly List<Image> _contacts = new();

        private float _hitUntil;

        /// <summary>
        /// 計器を防衛戦の表示値に接続する
        /// </summary>
        /// <param name="viewModel">防衛戦の表示値</param>
        /// <param name="scope">画面の有効期間</param>
        public void Bind(IHudViewModel viewModel, IScope scope) {
            ShowContacts(viewModel.Contacts);
            viewModel.UpdatedContactsEvent.Subscribe(() => ShowContacts(viewModel.Contacts)).RegisterTo(scope);
            viewModel.HitEvent.Subscribe(() => _hitUntil = Time.time + 0.14f).RegisterTo(scope);
            viewModel.Warning.Subscribe(value => {
                _warning.SetActive(value.Danger);
                _bossFill.transform.parent.gameObject.SetActive(value.CommanderHealth > 0.0f);
                SetFill(_bossFill, value.CommanderHealth);
            }).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void UpdateInternal(float deltaTime) {
            base.UpdateInternal(deltaTime);
            _hitMarker.SetActive(Time.time < _hitUntil);
            _hitMarker.transform.localScale = Vector3.one * (1.0f + Mathf.Max(0.0f, _hitUntil - Time.time) * 3.0f);
            _warning.transform.localScale = Vector3.one * (1.0f + 0.035f * Mathf.Sin(Time.time * 12.0f));
        }

        /// <summary>
        /// 投影済みのマーカーを配置し、余った機体を非表示にする
        /// </summary>
        /// <param name="contacts">表示するマーカーの一覧</param>
        private void ShowContacts(IReadOnlyList<(Vector2 Offset, RadarContact Type)> contacts) {
            for (var i = 0; i < contacts.Count; i++) {
                SetContact(i, contacts[i].Offset, contacts[i].Type);
            }

            for (var i = contacts.Count; i < _contacts.Count; i++) {
                _contacts[i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// カメラ基準の水平距離をレーダーの範囲に収める
        /// </summary>
        /// <param name="index">表示順</param>
        /// <param name="offset">水平距離</param>
        /// <param name="type">表示種別</param>
        private void SetContact(int index, Vector2 offset, RadarContact type) {
            while (index >= _contacts.Count) {
                var contact = Instantiate(_contact, _radar);
                contact.transform.SetAsFirstSibling();
                _contacts.Add(contact);
            }

            var marker = _contacts[index];
            marker.gameObject.SetActive(true);
            marker.rectTransform.anchoredPosition = Vector2.ClampMagnitude(offset / 36.0f, 1.0f) * (_radar.rect.width * 0.41f);
            marker.rectTransform.sizeDelta = Vector2.one * (type is RadarContact.Relay or RadarContact.Commander ? 13.0f : 8.0f);
            marker.color = type switch {
                RadarContact.Relay => Blue,
                RadarContact.Commander => Red,
                RadarContact.Sniper => new Color32(225, 144, 255, 255),
                _ => Amber
            };
        }
    }
}
