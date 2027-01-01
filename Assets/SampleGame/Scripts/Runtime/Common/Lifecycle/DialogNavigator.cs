using System.Collections.Generic;
using System.Threading;
using System;
using Cysharp.Threading.Tasks;
using GameFramework.UISystem;
using SampleGame.Application;
using SampleGame.Presentation;
using SampleGame.View;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// 所属スコープの寿命で、共通の Dialog Manager に表示を依頼する
    /// </summary>
    internal sealed class DialogNavigator : IDialogNavigator, IDisposable {
        private readonly CancellationTokenSource _lifetime = new();
        private readonly CancellationToken _lifetimeToken;

        [Inject]
        private UIDialogManager _dialogManager;

        /// <summary>
        /// 所属スコープの終了を追跡するトークンを保持する
        /// </summary>
        public DialogNavigator() {
            _lifetimeToken = _lifetime.Token;
        }

        /// <inheritdoc/>
        public async UniTask<bool> ShowMessageDialogAsync(string title, string message, string subTitle, string decideText, string cancelText, CancellationToken cancellationToken) {
            var parameter = new MessageDialogPresenter.Parameters(title, subTitle, message, decideText, cancelText);
            var result = await ShowAsync<MessageUIScreen, MessageDialogPresenter, MessageDialogPresenter.Parameters, MessageDialogPresenter.Result>(
                parameter, cancellationToken);
            return result == MessageDialogPresenter.Result.Decided;
        }

        /// <inheritdoc/>
        public UniTask<int> ShowSelectionDialogAsync(string title, IReadOnlyList<string> itemLabels, string closeText,
            CancellationToken cancellationToken) {
            var parameter = new SelectionDialogPresenter.Parameters(title, itemLabels, closeText);
            return ShowAsync<SelectionUIScreen, SelectionDialogPresenter, SelectionDialogPresenter.Parameters, int>(parameter, cancellationToken);
        }

        /// <inheritdoc/>
        public void Dispose() {
            using (_lifetime) {
                _lifetime.Cancel();
            }
        }

        /// <summary>
        /// 所有スコープと呼び出し元の有効期間で表示する
        /// </summary>
        /// <typeparam name="TScreen">表示する View の型</typeparam>
        /// <typeparam name="TPresenter">表示を管理する Presenter の型</typeparam>
        /// <typeparam name="TParameters">表示パラメーターの型</typeparam>
        /// <typeparam name="TResult">表示結果の型</typeparam>
        /// <param name="parameter">Presenter に渡す表示パラメーター</param>
        /// <param name="cancellationToken">表示要求を中止するトークン</param>
        private async UniTask<TResult> ShowAsync<TScreen, TPresenter, TParameters, TResult>(TParameters parameter, CancellationToken cancellationToken)
            where TScreen : UIScreen
            where TPresenter : UIDialogPresenter<TScreen, TParameters, TResult> {
            _lifetimeToken.ThrowIfCancellationRequested();
            using var linked = cancellationToken.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(_lifetimeToken, cancellationToken)
                : null;
            return await _dialogManager.ShowAsync<TScreen, TPresenter, TParameters, TResult>(parameter, linked?.Token ?? _lifetimeToken);
        }
    }
}
