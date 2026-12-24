using System.Collections;
using System.Collections.Generic;
using GameFramework.UISystem;
using GameFramework;
using SampleGame.View;
using VContainer;

namespace SampleGame.Presentation {
    /// <summary>
    /// 選択肢 Dialog の表示と選択結果を管理する
    /// </summary>
    public sealed class SelectionDialogPresenter : UIDialogPresenter<SelectionUIScreen, SelectionDialogPresenter.Parameters, int> {
        /// <summary>Dialog Prefab のアセット ID</summary>
        public const string AssetId = "Assets/SampleGame/UI/Resident/Prefabs/Screen/pfb_ui_resident_selection_screen.prefab";

        /// <summary>
        /// 選択画面に表示する内容
        /// </summary>
        public readonly struct Parameters {
            /// <summary>タイトル</summary>
            public string Title { get; }
            /// <summary>選択肢の文言</summary>
            public IReadOnlyList<string> ItemLabels { get; }
            /// <summary>閉じるボタンの文言</summary>
            public string CloseText { get; }

            /// <summary>
            /// 選択画面の表示内容を設定
            /// </summary>
            /// <param name="title">タイトル</param>
            /// <param name="itemLabels">選択肢の文言</param>
            /// <param name="closeText">閉じるボタンの文言</param>
            public Parameters(string title, IReadOnlyList<string> itemLabels, string closeText) {
                Title = title;
                ItemLabels = itemLabels;
                CloseText = closeText;
            }
        }

        [Inject]
        private IBackdropService _backdrop;

        /// <inheritdoc/>
        public override string ScreenAssetId => AssetId;

        /// <inheritdoc/>
        protected override IEnumerator InitializeRoutine(IScope scope) {
            var view = View;
            view.Setup(Parameter.Title, Parameter.ItemLabels, Parameter.CloseText);
            view.SelectedIndexEvent.Subscribe(Complete).RegisterTo(scope);
            yield break;
        }

        /// <inheritdoc/>
        protected override void PreShow(IScope scope) {
            _backdrop.ShowBehind(() => SortingOrder).RegisterTo(scope);
        }
    }
}
