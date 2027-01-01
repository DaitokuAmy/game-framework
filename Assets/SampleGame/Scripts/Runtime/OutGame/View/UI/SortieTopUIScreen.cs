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
    /// 出撃メニューの項目と、選択中の項目の説明を表示する
    /// </summary>
    public class SortieTopUIScreen : AnimatableUIScreen {
        [SerializeField, Tooltip("項目のButtonViewリスト")]
        private ButtonUIView[] _buttonViews;
        [SerializeField, Tooltip("選択中の項目名を表示するテキスト")]
        private TMP_Text _informationHeading;
        [SerializeField, Tooltip("選択中の項目の説明を表示するテキスト")]
        private TMP_Text _informationText;
        [SerializeField, Tooltip("ボタンと同じ順番で設定する項目の説明")]
        private string[] _itemDescriptions;

        private readonly ObservableEvent<int> _selectedIndexEvent = new();

        /// <summary>選択通知</summary>
        public IReadOnlyObservableEvent<int> SelectedIndexEvent => _selectedIndexEvent;

        /// <summary>
        /// 最初の操作項目を初期選択先にする
        /// </summary>
        public void SetDefaultItemFocus() {
            _buttonViews[1].Text = "兵装変更";
            DefaultFocus = _buttonViews[0].GetComponentInChildren<Button>(true);
        }

        /// <summary>
        /// 保存中は操作を止め、初期保存の失敗時は再試行とタイトル復帰だけを許可する
        /// </summary>
        /// <param name="saving">保存中か</param>
        /// <param name="retry">初期保存の再試行が必要か</param>
        /// <param name="valid">出撃可能な装備か</param>
        public void SetSaveState(bool saving, bool retry, bool valid) {
            for (var i = 0; i < _buttonViews.Length; i++) {
                var button = _buttonViews[i].GetComponentInChildren<Button>(true);
                button.interactable = !saving && (retry ? i == 0 || i == 4 : i != 0 || valid);
            }
            _buttonViews[0].Text = saving ? "保存中…" : retry ? "保存を再試行" : "出撃";
            var index = valid || retry ? 0 : 1;
            DefaultFocus = _buttonViews[index].GetComponentInChildren<Button>(true);
            ShowItemInformation(index);
            if (!valid) {
                _informationText.text = saving ? "初期装備を保存しています" : retry
                    ? "初期装備を保存できませんでした" : "装備が無効です。兵科を確認してください";
            }
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            ShowItemInformation(0);

            for (var i = 0; i < _buttonViews.Length; i++) {
                var index = i;
                _buttonViews[i].ClickedSubject.TakeUntil(scope).Subscribe(_ => _selectedIndexEvent.Invoke(index));
                var button = _buttonViews[i].GetComponentInChildren<Button>(true);
                button.OnSelectAsObservable()
                    .TakeUntil(scope)
                    .Subscribe(_ => ShowItemInformation(index));
            }
        }

        /// <summary>
        /// 選択された項目の名前と説明を表示する
        /// </summary>
        /// <param name="index">選択された項目のインデックス</param>
        private void ShowItemInformation(int index) {
            _informationHeading.text = _buttonViews[index].Text;
            _informationText.text = _itemDescriptions[index];
        }
    }
}
