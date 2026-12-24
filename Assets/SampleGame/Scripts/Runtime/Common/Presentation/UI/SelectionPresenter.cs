using System.Collections;
using System;
using GameFramework.UISystem;
using GameFramework;
using SampleGame.View;
using VContainer;

namespace SampleGame.Presentation {
    /// <summary>
    /// 選択肢 Dialog の表示と選択結果を管理する
    /// </summary>
    public sealed class SelectionPresenter : UIDialogPresenter<SelectionUIDialog, Action<SelectionUIDialog>, int> {
        /// <summary>Dialog Prefab のアセット ID</summary>
        public const string AssetId = "Assets/SampleGame/UI/Resident/Prefabs/Dialog/pfb_ui_resident_selection_dialog.prefab";

        [Inject]
        private IBackdropService _backdrop;
        private readonly int _sortingOrder;

        /// <inheritdoc/>
        public override string ScreenAssetId => AssetId;

        /// <summary>
        /// Dialog の描画順の基準値を設定する
        /// </summary>
        /// <param name="sortingOrder">Dialog スタックの最背面の描画順</param>
        public SelectionPresenter(int sortingOrder) {
            _sortingOrder = sortingOrder;
        }

        /// <inheritdoc/>
        protected override IEnumerator InitializeRoutine(IScope scope) {
            var view = View;
            Parameter(view);
            view.SelectedIndexEvent += Complete;
            scope.ExpiredEvent += () => view.SelectedIndexEvent -= Complete;
            yield break;
        }

        /// <inheritdoc/>
        protected override void PreShow(IScope scope) {
            _backdrop.ShowBehind(_sortingOrder).RegisterTo(scope);
        }
    }
}
