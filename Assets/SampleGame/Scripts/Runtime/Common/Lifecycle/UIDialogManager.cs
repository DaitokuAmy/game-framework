using System.Threading;
using System;
using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using SampleGame.Infrastructure;
using UnityEngine;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// SampleGame の Dialog の準備、表示、更新、解放を管理する
    /// </summary>
    public sealed class UIDialogManager : IDisposable {
        private readonly UIScreenPrefabLoader _loader = new();
        private UIDialogEngine _engine;

        /// <summary>
        /// Dialog を先読みし、表示に使う Presenter の生成処理を登録する
        /// </summary>
        /// <typeparam name="TScreen">対応する View 型</typeparam>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <param name="resolver">Presenter に依存を注入する Resolver</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public UniTask LoadAsync<TScreen, TPresenter>(IObjectResolver resolver, CancellationToken cancellationToken = default)
            where TScreen : UIScreen
            where TPresenter : UIScreenPresenter<TScreen>, new() {
            return _engine.LoadAsync<TScreen, TPresenter>(CreatePresenter, cancellationToken);

            TPresenter CreatePresenter() {
                var presenter = new TPresenter();
                resolver.Inject(presenter);
                return presenter;
            }
        }

        /// <summary>
        /// 未使用の先読み済み Dialog を解放し、Presenter の生成処理の登録を解除する
        /// </summary>
        /// <typeparam name="TPresenter">先読みを解除する Dialog の Presenter 型</typeparam>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public UniTask UnloadAsync<TPresenter>(CancellationToken cancellationToken = default) where TPresenter : UIScreenPresenter {
            return _engine.UnloadAsync<TPresenter>(cancellationToken);
        }

        /// <summary>
        /// Dialog を表示し、閉じた後に結果を返す
        /// </summary>
        /// <typeparam name="TScreen">対応する View 型</typeparam>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <typeparam name="TParameters">表示時に渡すパラメーターの型</typeparam>
        /// <typeparam name="TResult">Dialog の結果型</typeparam>
        /// <param name="parameter">Dialog の表示時に渡すパラメーター</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public UniTask<TResult> ShowAsync<TScreen, TPresenter, TParameters, TResult>(TParameters parameter, CancellationToken cancellationToken = default)
            where TScreen : UIScreen
            where TPresenter : UIDialogPresenter<TScreen, TParameters, TResult> {
            return _engine.ShowAsync<TScreen, TPresenter, TParameters, TResult>(parameter, cancellationToken);
        }

        /// <inheritdoc/>
        public void Dispose() {
            _engine?.Dispose();
            _engine = null;
            _loader.Dispose();
        }

        /// <summary>
        /// 更新停止時にロード登録と未使用の Dialog を即座に解放する
        /// </summary>
        /// <typeparam name="TPresenter">解放する Dialog の Presenter 型</typeparam>
        internal void Unload<TPresenter>() where TPresenter : UIScreenPresenter => _engine.Unload<TPresenter>();

        /// <summary>
        /// ゲーム内時間の倍率に依存せず Engine の通常更新を進める
        /// </summary>
        internal void Tick() => _engine?.Tick(Time.unscaledDeltaTime);

        /// <summary>
        /// ゲーム内時間の倍率に依存せず Engine の後更新を進める
        /// </summary>
        internal void LateTick() => _engine?.LateTick(Time.unscaledDeltaTime);

        /// <summary>
        /// UI ルートの Canvas を親にして Dialog 用 Engine を生成
        /// </summary>
        /// <param name="screenRoot">Canvas の配置先を持つ UI ルート</param>
        /// <param name="focus">画面とダイアログで共有するフォーカス管理</param>
        [Inject]
        private void Initialize(UIScreenRoot screenRoot, UIScreenFocus focus) {
            var canvas = screenRoot.Canvas;
            if (canvas == null) {
                throw new InvalidOperationException("The UI screen root must reference a Canvas.");
            }

            _engine = new UIDialogEngine(_loader, canvas.transform, focus);
        }
    }
}
