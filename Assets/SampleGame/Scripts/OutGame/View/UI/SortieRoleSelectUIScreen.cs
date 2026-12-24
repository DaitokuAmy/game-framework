using System;
using System.Linq;
using GameFramework.UISystem;
using R3;
using SampleGame.Core;
using SampleGameEngine;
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
            private SortieRole _role;
            [SerializeField, Tooltip("兵科のボタン")]
            private ButtonUIView _button;

            /// <summary>対象の兵科</summary>
            public SortieRole Role => _role;
            /// <summary>兵科のボタン</summary>
            public ButtonUIView Button => _button;
        }

        [SerializeField, Tooltip("表示する兵科とボタン")]
        private RoleOption[] _options;

        /// <summary>決定した兵科の通知</summary>
        public Observable<SortieRole> SelectedRoleSubject => _options
            .Select(option => option.Button.ClickedSubject.Select(_ => option.Role))
            .Merge();

        /// <summary>
        /// 最初の兵科を初期選択先にする
        /// </summary>
        public void SetDefaultItemFocus() => DefaultFocus = _options[0].Button.GetComponentInChildren<Button>(true);
    }
}
