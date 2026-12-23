using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using SampleGame.Application;
using SampleGame.Core;
using VContainer;

namespace SampleGame.OutGame.Application {
    /// <summary>
    /// 出撃準備の画面操作と出撃確認を進める
    /// </summary>
    public sealed class SortieUseCase {
        [Inject]
        private IAppNavigator _appNavigator;
        [Inject]
        private IDialogNavigator _dialogNavigator;

        private bool _confirmingDeparture;

        /// <summary>決定したミッションの ID</summary>
        public string SelectedMissionId { get; private set; }

        /// <summary>情報を表示する兵科</summary>
        public SortieRole SelectedRole { get; private set; }

        /// <summary>
        /// ミッション選択を開く
        /// </summary>
        public UniTask OpenMissionSelectionAsync() {
            SelectedMissionId = null;
            return _appNavigator.TransitionToSortieMissionSelectAsync();
        }

        /// <summary>
        /// 兵科選択を開く
        /// </summary>
        public UniTask OpenRoleSelectionAsync() => _appNavigator.TransitionToSortieRoleSelectAsync();

        /// <summary>
        /// 選択した兵科の情報を開く
        /// </summary>
        /// <param name="role">決定した兵科</param>
        public UniTask OpenRoleInformationAsync(SortieRole role) {
            SelectedRole = role;
            return _appNavigator.TransitionToSortieRoleInformationAsync();
        }

        /// <summary>
        /// ミッション選択から難易度選択を開く
        /// </summary>
        /// <param name="missionId">決定したミッションの ID</param>
        public UniTask OpenDifficultySelectionAsync(string missionId) {
            SelectedMissionId = missionId;
            return _appNavigator.TransitionToSortieDifficultySelectAsync();
        }

        /// <summary>
        /// 出撃の確認を表示し、承認された場合に Battle への遷移を依頼する
        /// </summary>
        /// <param name="cancellationToken">難易度選択画面が閉じたときに確認を中止するトークン</param>
        public async UniTask ConfirmDepartureAsync(CancellationToken cancellationToken) {
            if (_confirmingDeparture || cancellationToken.IsCancellationRequested) {
                return;
            }

            using var confirmationScope = new DisposableScope();
            confirmationScope.ExpiredEvent += () => _confirmingDeparture = false;
            _confirmingDeparture = true;

            var confirmed = await _dialogNavigator.ShowMessageDialogAsync("出撃確認", "選択した難易度で出撃しますか？",
                decideText: "出撃", useBackgroundCancel: true, cancellationToken: cancellationToken);
            if (confirmed && !cancellationToken.IsCancellationRequested) {
                await _appNavigator.TransitionToBattleAsync();
            }
        }

        /// <summary>
        /// 出撃準備を一つ前の画面に戻す
        /// </summary>
        public void Back() => _appNavigator.Back();
    }
}
