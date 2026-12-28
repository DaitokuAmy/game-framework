using System;
using GameFramework;
using GameFramework.UISystem;
using R3;
using R3.Triggers;
using SampleGameEngine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// 出撃画面の兵科選択を表示する
    /// </summary>
    public class SortieRoleSelectUIScreen : AnimatableUIScreen {
        /// <summary>兵科と選択ボタンの組</summary>
        [Serializable]
        private sealed class RoleOption {
            [SerializeField, Tooltip("選択する兵科")]
            private SortieRoleKey _role;
            [SerializeField, Tooltip("兵科のボタン")]
            private ButtonUIView _button;

            /// <summary>対象の兵科</summary>
            public SortieRoleKey Role => _role;
            /// <summary>兵科のボタン</summary>
            public ButtonUIView Button => _button;
        }

        [SerializeField, Tooltip("表示する兵科とボタン")]
        private RoleOption[] _options;
        [SerializeField, Tooltip("閲覧中の兵科")]
        private TMP_Text _heading;
        [SerializeField, Tooltip("閲覧中の武器の説明")]
        private TMP_Text _description;
        [SerializeField, Tooltip("装備付き全身像")]
        private RawImage _character;
        [SerializeField, Tooltip("武器の外観")]
        private RawImage _weapon;
        [SerializeField, Tooltip("兵科順の全身像")]
        private Texture2D[] _previews;
        [SerializeField, Tooltip("兵科順の武器画像")]
        private Texture2D[] _weapons;

        private readonly ObservableEvent<SortieRoleKey> _selectedRoleEvent = new();
        private readonly ObservableEvent<SortieRoleKey> _previewRoleEvent = new();

        private SortieRoleKey? _previewRole;

        /// <summary>閲覧中の候補があるか</summary>
        public bool HasPreview => _previewRole.HasValue;
        /// <summary>閲覧中の兵科の変更通知</summary>
        public IReadOnlyObservableEvent<SortieRoleKey> PreviewRoleEvent => _previewRoleEvent;
        /// <summary>決定した兵科の通知</summary>
        public IReadOnlyObservableEvent<SortieRoleKey> SelectedRoleEvent => _selectedRoleEvent;

        /// <summary>
        /// 対応する兵科だけを表示し、確定中の兵科に印を付ける
        /// </summary>
        /// <param name="confirmed">保存済みの有効な兵科</param>
        public void SetConfirmedRole(SortieRoleKey? confirmed) {
            foreach (var option in _options) {
                var supported = option.Role == SortieRoleKey.Ranger || option.Role == SortieRoleKey.WingDiver;
                option.Button.gameObject.SetActive(supported);
                if (!supported) {
                    continue;
                }
                var name = option.Button.Text.Replace("　確定", string.Empty);
                option.Button.Text = option.Role == confirmed ? name + "　確定" : name;
                if (option.Role == (_previewRole ?? confirmed ?? SortieRoleKey.Ranger)) {
                    DefaultFocus = option.Button.GetComponentInChildren<Button>(true);
                    ShowPreview(option.Role);
                }
            }
        }

        /// <summary>
        /// 3D を利用できない場合だけキャラの静止画を表示する
        /// </summary>
        /// <param name="visible">静止画を表示するか</param>
        public void SetCharacterFallback(bool visible) => _character.enabled = visible;

        /// <summary>
        /// 閲覧中の兵科に装備した武器の名前を表示する
        /// </summary>
        /// <param name="description">装備の表示名または利用不可の理由</param>
        public void SetPreviewDescription(string description) => _description.text = description;

        /// <summary>
        /// 武器一覧が開いている間は兵科一覧を残して入力だけ止める
        /// </summary>
        /// <param name="enabled">一覧を操作できるか</param>
        public void SetPanelInput(bool enabled) {
            Interactable = enabled;
            BlocksRaycasts = enabled;
            _heading.enabled = enabled;
            _description.enabled = enabled;
        }

        /// <summary>
        /// 戻った画面の閲覧候補をもう一度表示する
        /// </summary>
        public void RestorePreview() {
            if (_previewRole is { } role) {
                ShowPreview(role);
            }
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            foreach (var option in _options) {
                if (option.Role != SortieRoleKey.Ranger && option.Role != SortieRoleKey.WingDiver) {
                    continue;
                }
                var button = option.Button.GetComponentInChildren<Button>(true);
                button.OnSelectAsObservable().TakeUntil(scope).Subscribe(_ => ShowPreview(option.Role));
                button.OnPointerEnterAsObservable().TakeUntil(scope).Subscribe(_ => ShowPreview(option.Role));
                option.Button.ClickedSubject.TakeUntil(scope).Subscribe(_ => {
                    ShowPreview(option.Role);
                    _selectedRoleEvent.Invoke(option.Role);
                });
            }
        }

        /// <summary>
        /// 確定欄を維持しながら中央の閲覧対象を切り替える
        /// </summary>
        /// <param name="role">閲覧対象の兵科</param>
        private void ShowPreview(SortieRoleKey role) {
            _previewRole = role;
            var ranger = role == SortieRoleKey.Ranger;
            _heading.text = ranger ? "閲覧中　0001　遊撃兵" : "閲覧中　0002　高速射手";
            _description.text = string.Empty;
            _character.texture = _previews[(int)role];
            _weapon.texture = _weapons[(int)role];
            SetCharacterFallback(false);
            _previewRoleEvent.Invoke(role);
        }
    }
}
