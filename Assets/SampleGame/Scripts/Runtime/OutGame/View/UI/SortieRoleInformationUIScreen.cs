using System;
using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// 選択した兵科のプロフィールを表示する
    /// </summary>
    public class SortieRoleInformationUIScreen : AnimatableUIScreen {
        /// <summary>兵科情報画面で使う表示設定</summary>
        [Serializable]
        private sealed class RoleProfile {
            [SerializeField, Tooltip("対象の兵科")]
            private SortieRole _role;
            [SerializeField, Tooltip("表示名")]
            private string _name;
            [SerializeField, Tooltip("兵科のアイコン")]
            private Sprite _icon;
            [SerializeField, Tooltip("兵科の特徴を表す見出し")]
            private string _tagline;
            [SerializeField, TextArea, Tooltip("兵科の特徴")]
            private string _description;

            /// <summary>対象の兵科</summary>
            public SortieRole Role => _role;
            /// <summary>兵科の表示名</summary>
            public string Name => _name;
            /// <summary>兵科のアイコン</summary>
            public Sprite Icon => _icon;
            /// <summary>兵科の特徴を表す見出し</summary>
            public string Tagline => _tagline;
            /// <summary>兵科の特徴</summary>
            public string Description => _description;
        }

        [SerializeField, Tooltip("兵科ごとのプロフィール")]
        private RoleProfile[] _profiles;
        [SerializeField, Tooltip("兵科の表示名")]
        private TextMeshProUGUI _roleName;
        [SerializeField, Tooltip("兵科のアイコン")]
        private Image _roleIcon;
        [SerializeField, Tooltip("兵科の特徴を表す見出し")]
        private TextMeshProUGUI _tagline;
        [SerializeField, Tooltip("兵科の特徴")]
        private TextMeshProUGUI _description;
        [SerializeField, Tooltip("兵科情報を閉じるボタン")]
        private Button _closeButton;

        private readonly ObservableEvent _closeEvent = new();

        /// <summary>兵科情報を閉じる操作の通知</summary>
        public IReadOnlyObservableEvent CloseEvent => _closeEvent;

        /// <summary>兵科情報を表示する Canvas の描画順</summary>
        public int SortingOrder => GetComponent<Canvas>().sortingOrder;

        /// <summary>
        /// 閉じるボタンを初期選択先にする
        /// </summary>
        public void SetDefaultCloseFocus() {
            DefaultFocus = _closeButton;
        }

        /// <summary>
        /// 指定された兵科のプロフィールを更新する
        /// </summary>
        /// <param name="role">表示する兵科</param>
        public void ShowRole(SortieRole role) {
            var profile = Array.Find(_profiles, candidate => candidate.Role == role);
            _roleName.text = profile?.Name ?? "兵科情報";
            _roleIcon.sprite = profile?.Icon;
            _roleIcon.enabled = _roleIcon.sprite != null;
            _tagline.text = profile?.Tagline ?? string.Empty;
            _description.text = profile?.Description ?? string.Empty;
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            _closeButton.OnClickAsObservable().TakeUntil(scope).Subscribe(_ => _closeEvent.Invoke());
        }
    }
}
