using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Battle.Application;
using SampleGame.Battle.Presentation;
using SampleGame.Lifecycle;
using SampleGame.Presentation;
using SampleGame.View;
using VContainer;

namespace SampleGame.Battle.Lifecycle {
    /// <summary>
    /// バトルのポーズダイアログを共通のダイアログ管理に接続する
    /// </summary>
    internal sealed class PauseDialogNavigator : IPauseDialogNavigator {
        [Inject]
        private UIDialogManager _dialogManager;

        /// <inheritdoc/>
        async UniTask<bool> IPauseDialogNavigator.ShowAsync(CancellationToken cancellationToken) {
            var parameter = new MessageDialogPresenter.Parameters("ポーズ", "", "", "撤退する…", "戦闘再開");
            var result = await _dialogManager.ShowAsync<MessageUIScreen, PauseDialogPresenter, MessageDialogPresenter.Parameters,
                MessageDialogPresenter.Result>(parameter, cancellationToken);
            return result == MessageDialogPresenter.Result.Decided;
        }
    }
}
