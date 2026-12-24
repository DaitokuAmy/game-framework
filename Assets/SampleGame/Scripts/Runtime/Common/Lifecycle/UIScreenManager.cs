using System.Threading;
using System;
using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using GameFramework;
using UnityEngine;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// SampleGame の画面の生成、表示、更新、解放を管理する
    /// </summary>
    public sealed class UIScreenManager : IDisposable {
        private readonly UIPrefabLoader _loader = new();
        private UIScreenEngine _engine;

        /// <summary>
        /// シーンに用意された Canvas を親にして画面用 Engine を生成する
        /// </summary>
        /// <param name="canvas">画面の配置先</param>
        /// <param name="focus">画面とダイアログで共有するフォーカス管理</param>
        internal UIScreenManager(Canvas canvas, UIScreenFocus focus) {
            if (canvas == null) {
                throw new ArgumentNullException(nameof(canvas));
            }

            _engine = new UIScreenEngine(_loader, canvas.transform, focus);
        }

        /// <summary>
        /// Presenter に対応する画面をロードする
        /// </summary>
        /// <typeparam name="TScreen">画面の View 型</typeparam>
        /// <typeparam name="TPresenter">ロードを識別する Presenter 型</typeparam>
        /// <param name="createPresenter">画面用の Presenter を生成する処理</param>
        /// <param name="cancellationToken">ロードを中止するトークン</param>
        public UniTask LoadAsync<TScreen, TPresenter>(Func<TPresenter> createPresenter, CancellationToken cancellationToken = default)
            where TScreen : UIScreen where TPresenter : UIScreenPresenter<TScreen> {
            return _engine.LoadAsync<TScreen, TPresenter>(createPresenter, cancellationToken);
        }

        /// <summary>
        /// Presenter に対応する画面を表示する
        /// </summary>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <param name="immediate">開閉アニメーションを省略するか</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        /// <param name="direction">開閉アニメーションに渡す遷移方向</param>
        public UniTask ShowAsync<TPresenter>(bool immediate = false, CancellationToken cancellationToken = default,
            TransitionDirection direction = TransitionDirection.Forward)
            where TPresenter : UIScreenPresenter => _engine.ShowAsync<TPresenter>(immediate, cancellationToken, direction);

        /// <summary>
        /// Presenter に対応する画面を非表示にする
        /// </summary>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <param name="immediate">開閉アニメーションを省略するか</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        /// <param name="direction">開閉アニメーションに渡す遷移方向</param>
        public UniTask HideAsync<TPresenter>(bool immediate = false, CancellationToken cancellationToken = default,
            TransitionDirection direction = TransitionDirection.Forward)
            where TPresenter : UIScreenPresenter => _engine.HideAsync<TPresenter>(immediate, cancellationToken, direction);

        /// <summary>
        /// ロード済みの Presenter を取得する
        /// </summary>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <param name="presenter">取得した Presenter</param>
        /// <returns>ロード済みの Presenter が見つかった場合は true</returns>
        public bool TryGetPresenter<TPresenter>(out TPresenter presenter) where TPresenter : UIScreenPresenter {
            return _engine.TryGetPresenter(out presenter);
        }

        /// <summary>
        /// Presenter に対応する画面を解放する
        /// </summary>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        public UniTask UnloadAsync<TPresenter>(CancellationToken cancellationToken = default) where TPresenter : UIScreenPresenter {
            return _engine?.UnloadAsync<TPresenter>(cancellationToken) ?? UniTask.CompletedTask;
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
