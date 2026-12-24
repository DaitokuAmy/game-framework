using System.Threading;
using System;
using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using SampleGame.Infrastructure;
using GameFramework;
using UnityEngine;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// SampleGame の画面の生成、表示、更新、解放を管理する
    /// </summary>
    public sealed class UIScreenManager : IDisposable {
        private readonly UIScreenPrefabLoader _loader = new();
        private UIScreenEngine _engine;

        /// <summary>
        /// Presenter に対応する画面をロードする
        /// </summary>
        /// <typeparam name="TScreen">画面の View 型</typeparam>
        /// <typeparam name="TPresenter">ロードを識別する Presenter 型</typeparam>
        /// <param name="resolver">Presenter に依存を注入する Resolver</param>
        /// <param name="cancellationToken">ロードを中止するトークン</param>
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
        /// Presenter に対応する画面を表示する
        /// </summary>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <param name="immediate">開閉アニメーションを省略するか</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        /// <param name="direction">開閉アニメーションに渡す遷移方向</param>
        public UniTask ShowAsync<TPresenter>(bool immediate = false, CancellationToken cancellationToken = default, TransitionDirection direction = TransitionDirection.Forward)
            where TPresenter : UIScreenPresenter => _engine.ShowAsync<TPresenter>(immediate, cancellationToken, direction);

        /// <summary>
        /// Presenter に対応する画面を非表示にする
        /// </summary>
        /// <typeparam name="TPresenter">対象の Presenter 型</typeparam>
        /// <param name="immediate">開閉アニメーションを省略するか</param>
        /// <param name="cancellationToken">操作を中止するトークン</param>
        /// <param name="direction">開閉アニメーションに渡す遷移方向</param>
        public UniTask HideAsync<TPresenter>(bool immediate = false, CancellationToken cancellationToken = default, TransitionDirection direction = TransitionDirection.Forward)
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
            _engine?.Dispose();
            _engine = null;
            _loader.Dispose();
        }

        /// <summary>
        /// 更新停止時にロード済み画面を即座に解放する
        /// </summary>
        /// <typeparam name="TPresenter">解放する画面の Presenter 型</typeparam>
        internal void Unload<TPresenter>() where TPresenter : UIScreenPresenter => _engine.Unload<TPresenter>();

        /// <summary>
        /// Engine の通常更新を進める
        /// </summary>
        internal void Tick() => _engine?.Tick(Time.deltaTime);

        /// <summary>
        /// Engine の後更新を進める
        /// </summary>
        internal void LateTick() => _engine?.LateTick(Time.deltaTime);

        /// <summary>
        /// UI ルートの Canvas を親にして画面用 Engine を生成
        /// </summary>
        /// <param name="screenRoot">Canvas の配置先を持つ UI ルート</param>
        /// <param name="focus">画面とダイアログで共有するフォーカス管理</param>
        [Inject]
        private void Initialize(UIScreenRoot screenRoot, UIScreenFocus focus) {
            var canvas = screenRoot.Canvas;
            if (canvas == null) {
                throw new InvalidOperationException("The UI screen root must reference a Canvas.");
            }

            _engine = new UIScreenEngine(_loader, canvas.transform, focus);
        }
    }
}
