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
        public void SetDefaultItemFocus() => DefaultFocus = _buttonViews[0].GetComponentInChildren<Button>(true);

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
