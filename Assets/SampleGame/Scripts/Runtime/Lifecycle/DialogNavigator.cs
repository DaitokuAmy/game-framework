using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using SampleGame.Application;
using SampleGame.Presentation;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// 所属スコープで Presenter を生成し、共通の Dialog Manager に表示を依頼する
    /// </summary>
    internal sealed class DialogNavigator : IDialogNavigator, IDisposable {
        private readonly CancellationTokenSource _lifetime = new();
        private readonly CancellationToken _lifetimeToken;
        private readonly IObjectResolver _resolver;
        private readonly UIDialogManager _dialogs;

        /// <summary>
        /// 登録されたスコープの Resolver と共通の Dialog Manager を受け取る
        /// </summary>
        /// <param name="resolver">Presenter の依存を解決する Resolver</param>
        /// <param name="dialogs">アプリ内で共有する Dialog Manager</param>
        public DialogNavigator(IObjectResolver resolver, UIDialogManager dialogs) {
            _resolver = resolver;
            _dialogs = dialogs;
            _lifetimeToken = _lifetime.Token;
        }

        /// <inheritdoc/>
        public async UniTask<bool> ShowMessageDialogAsync(string title, string message, string subTitle, string decideText,
            string cancelText, bool useBackgroundCancel, CancellationToken cancellationToken) {
            var result = await ShowAsync<MessageUIDialog, MessagePresenter, MessageUIDialog.Result>(
                () => new MessagePresenter(UIDialogManager.DialogSortingOrder),
                view => view.Setup(title, subTitle, message, decideText, cancelText, useBackgroundCancel), cancellationToken);
            return result == MessageUIDialog.Result.Decide;
        }

        /// <inheritdoc/>
        public UniTask<int> ShowSelectionDialogAsync(string title, IReadOnlyList<string> itemLabels, string closeText,
            bool useBackgroundCancel, CancellationToken cancellationToken) {
            return ShowAsync<SelectionUIDialog, SelectionPresenter, int>(
                () => new SelectionPresenter(UIDialogManager.DialogSortingOrder),
                view => view.Setup(title, itemLabels, closeText, useBackgroundCancel), cancellationToken);
        }

        /// <inheritdoc/>
        public void Dispose() {
            using (_lifetime) {
                _lifetime.Cancel();
            }
        }

        /// <summary>
        /// Presenter に依存を注入し、所有スコープと呼び出し元の有効期間で表示する
        /// </summary>
        private async UniTask<TResult> ShowAsync<TScreen, TPresenter, TResult>(Func<TPresenter> createPresenter,
            Action<TScreen> configure, CancellationToken cancellationToken)
            where TScreen : UIScreen
            where TPresenter : UIDialogPresenter<TScreen, Action<TScreen>, TResult> {
            _lifetimeToken.ThrowIfCancellationRequested();
            using var linked = cancellationToken.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(_lifetimeToken, cancellationToken)
                : null;
            return await _dialogs.ShowAsync<TScreen, TPresenter, Action<TScreen>, TResult>(CreatePresenter, configure,
                linked?.Token ?? _lifetimeToken);

            TPresenter CreatePresenter() {
                var presenter = createPresenter();
                _resolver.Inject(presenter);
                return presenter;
            }
        }
    }
}
