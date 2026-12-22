using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.UISystem;
using SampleGame.Presentation;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// SampleGame の Dialog の準備、表示、更新、解放を管理する
    /// </summary>
    public sealed class UIDialogManager : IDisposable {
        /// <summary>Dialog の描画順の基準値</summary>
        private const int DialogSortingOrder = 5000;
        /// <summary>常駐 Dialog Prefab の格納先</summary>
        private const string ResidentDialogFolder = "Assets/SampleGame/UI/Resident/Prefabs/Dialog";

        /// <summary>
        /// メッセージの設定と選択結果を Dialog Engine に接続する
        /// </summary>
        internal sealed class MessagePresenter : UIDialogPresenter<MessageUIDialog, Action<MessageUIDialog>, MessageUIDialog.Result> {
            /// <inheritdoc/>
            public override string ScreenAssetId => $"{ResidentDialogFolder}/pfb_ui_resident_message_dialog.prefab";

            /// <inheritdoc/>
            protected override IEnumerator InitializeRoutine(IScope scope) {
                var view = View;
                Parameter(view);
                view.SelectedIndexEvent += OnSelected;
                scope.ExpiredEvent += () => view.SelectedIndexEvent -= OnSelected;
                yield break;
            }

            /// <summary>
            /// ボタンの選択をメッセージの結果に変換する
            /// </summary>
            private void OnSelected(int index) => Complete((MessageUIDialog.Result)index);
        }

        /// <summary>
        /// 選択肢の設定と選択結果を Dialog Engine に接続する
        /// </summary>
        internal sealed class SelectionPresenter : UIDialogPresenter<SelectionUIDialog, Action<SelectionUIDialog>, int> {
            /// <inheritdoc/>
            public override string ScreenAssetId => $"{ResidentDialogFolder}/pfb_ui_resident_selection_dialog.prefab";

            /// <inheritdoc/>
            protected override IEnumerator InitializeRoutine(IScope scope) {
                var view = View;
                Parameter(view);
                view.SelectedIndexEvent += Complete;
                scope.ExpiredEvent += () => view.SelectedIndexEvent -= Complete;
                yield break;
            }
        }

        private readonly UIPrefabLoader _loader = new();
        private readonly UIScreenManager _screens;
        private UIDialogEngine _engine;

        /// <summary>
        /// シーンに用意された Canvas を親にして Dialog 用 Engine を生成する
        /// </summary>
        /// <param name="canvas">Dialog の配置先</param>
        /// <param name="screens">常駐 Backdrop を保持する Screen Manager</param>
        internal UIDialogManager(Canvas canvas, UIScreenManager screens) {
            if (canvas == null) {
                throw new ArgumentNullException(nameof(canvas));
            }

            _screens = screens;
            _engine = new UIDialogEngine(_loader, canvas.transform, DialogSortingOrder);
        }

        /// <summary>
        /// 次に使う Dialog Prefab を表示前にロードする
        /// </summary>
        /// <typeparam name="TScreen">Dialog の View 型</typeparam>
        /// <typeparam name="TPresenter">先読みを識別する Presenter 型</typeparam>
        /// <param name="createPresenter">Dialog 用の Presenter を生成する処理</param>
        /// <param name="cancellationToken">先読みを中止するトークン</param>
        public UniTask PreloadAsync<TScreen, TPresenter>(Func<TPresenter> createPresenter, CancellationToken cancellationToken = default)
            where TScreen : UIScreen
            where TPresenter : UIScreenPresenter<TScreen> {
            return _engine.PreloadAsync<TScreen, TPresenter>(createPresenter, cancellationToken);
        }

        /// <summary>
        /// Dialog を表示し、閉じた後に結果を返す
        /// </summary>
        /// <typeparam name="TScreen">対応する View 型</typeparam>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <typeparam name="TParameter">表示時に渡すパラメーターの型</typeparam>
        /// <typeparam name="TResult">Dialog の結果型</typeparam>
        /// <param name="createPresenter">Dialog の Presenter を生成する処理</param>
        /// <param name="parameter">Dialog の表示時に渡すパラメーター</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public async UniTask<TResult> ShowAsync<TScreen, TPresenter, TParameter, TResult>(Func<TPresenter> createPresenter,
            TParameter parameter, CancellationToken cancellationToken = default)
            where TScreen : UIScreen
            where TPresenter : UIDialogPresenter<TScreen, TParameter, TResult> {
            cancellationToken.ThrowIfCancellationRequested();
            using var backdrop = _screens.TryGetPresenter<MainSessionNode.ResidentPresenter<BackdropUIScreen>>(out var presenter)
                ? presenter.ScreenView.Show(DialogSortingOrder - 1)
                : null;
            return await _engine.ShowAsync<TScreen, TPresenter, TParameter, TResult>(createPresenter, parameter, cancellationToken);
        }

        /// <summary>
        /// メッセージを表示し、決定またはキャンセルの結果を返す
        /// </summary>
        /// <param name="title">タイトル</param>
        /// <param name="subTitle">サブタイトル</param>
        /// <param name="content">本文</param>
        /// <param name="decideText">決定ボタンの文言</param>
        /// <param name="cancelText">キャンセルボタンの文言</param>
        /// <param name="useBackgroundCancel">背面タップでキャンセルするか</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public UniTask<MessageUIDialog.Result> OpenMessageDialogAsync(string title, string subTitle, string content, string decideText = "決定",
            string cancelText = "キャンセル", bool useBackgroundCancel = false, CancellationToken cancellationToken = default) {
            return ShowAsync<MessageUIDialog, MessagePresenter, Action<MessageUIDialog>, MessageUIDialog.Result>(
                () => new MessagePresenter(),
                view => view.Setup(title, subTitle, content, decideText, cancelText, useBackgroundCancel), cancellationToken);
        }

        /// <summary>
        /// 選択肢を表示し、選択結果のインデックスを返す
        /// </summary>
        /// <param name="title">タイトル</param>
        /// <param name="itemLabels">選択肢の文言</param>
        /// <param name="closeText">閉じるボタンの文言</param>
        /// <param name="useBackgroundCancel">背面タップでキャンセルするか</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public UniTask<int> OpenSelectionDialogAsync(string title, IReadOnlyList<string> itemLabels, string closeText = "閉じる",
            bool useBackgroundCancel = false, CancellationToken cancellationToken = default) {
            return ShowAsync<SelectionUIDialog, SelectionPresenter, Action<SelectionUIDialog>, int>(
                () => new SelectionPresenter(),
                view => view.Setup(title, itemLabels, closeText, useBackgroundCancel), cancellationToken);
        }

        /// <summary>
        /// 先読みして保持している未表示の Dialog を解放する
        /// </summary>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public UniTask UnloadAsync<TPresenter>(CancellationToken cancellationToken = default) where TPresenter : UIScreenPresenter {
            return _engine.UnloadAsync<TPresenter>(cancellationToken);
        }

        /// <inheritdoc/>
        public void Dispose() {
            try {
                _engine?.Dispose();
            }
            finally {
                _engine = null;
                _loader.Dispose();
            }
        }

        /// <summary>
        /// Engine の通常更新を進める
        /// </summary>
        internal void Tick() => _engine?.Tick(Time.deltaTime);

        /// <summary>
        /// Engine の後更新を進める
        /// </summary>
        internal void LateTick() => _engine?.LateTick(Time.deltaTime);
    }
}