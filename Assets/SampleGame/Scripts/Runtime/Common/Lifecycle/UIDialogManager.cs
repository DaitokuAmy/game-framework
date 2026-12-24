using System.Threading;
using System;
using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using GameFramework;
using UnityEngine;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// SampleGame の Dialog の準備、表示、更新、解放を管理する
    /// </summary>
    public sealed class UIDialogManager : IDisposable {
        /// <summary>Dialog の描画順の基準値</summary>
        internal const int DialogSortingOrder = 5000;

        private readonly UIPrefabLoader _loader = new();
        private UIDialogEngine _engine;

        /// <summary>
        /// シーンに用意された Canvas を親にして Dialog 用 Engine を生成する
        /// </summary>
        /// <param name="canvas">Dialog の配置先</param>
        /// <param name="focus">画面とダイアログで共有するフォーカス管理</param>
        internal UIDialogManager(Canvas canvas, UIScreenFocus focus) {
            if (canvas == null) {
                throw new ArgumentNullException(nameof(canvas));
            }

            _engine = new UIDialogEngine(_loader, canvas.transform, DialogSortingOrder, focus);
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
        public UniTask<TResult> ShowAsync<TScreen, TPresenter, TParameter, TResult>(Func<TPresenter> createPresenter,
            TParameter parameter, CancellationToken cancellationToken = default)
            where TScreen : UIScreen
            where TPresenter : UIDialogPresenter<TScreen, TParameter, TResult> {
            return _engine.ShowAsync<TScreen, TPresenter, TParameter, TResult>(createPresenter, parameter, cancellationToken);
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
