using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using SampleGame.Application;
using SampleGame.Battle.DomainService;
using UnityEngine;
using VContainer;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトルの一時停止、再開、確認後の撤退を扱う
    /// </summary>
    public sealed class PauseUseCase {
        [Inject]
        private IAppNavigator _appNavigator;
        [Inject]
        private IPauseDialogNavigator _pauseDialogNavigator;
        [Inject]
        private IDialogNavigator _dialogNavigator;
        [Inject]
        private IUserInputGateway _userInputGateway;
        [Inject]
        private BattleProgressDomainService _battleProgressDomainService;
        private DisposableScope _pauseScope;
        private CancellationTokenSource _dialogCancellation;

        /// <summary>バトルを一時停止しているか</summary>
        public bool IsPaused => _pauseScope != null;

        /// <summary>
        /// ポーズを開閉する。決着後は出撃準備に戻る
        /// </summary>
        /// <param name="cancellationToken">バトルの入力受付期間を表すトークン</param>
        public void Back(CancellationToken cancellationToken) {
            if (cancellationToken.IsCancellationRequested || _appNavigator.IsTransitioning) {
                return;
            }

            if (IsPaused) {
                _dialogCancellation?.Cancel();
                return;
            }

            if (_battleProgressDomainService.Finished) {
                _appNavigator.TransitionToSortieTopAsync().Forget();
                return;
            }

            PauseAsync(cancellationToken).Forget();
        }

        /// <summary>
        /// ポーズ中の選択を待ち、撤退が確定した場合は出撃準備に戻る
        /// </summary>
        /// <param name="cancellationToken">バトルの入力受付期間を表すトークン</param>
        private async UniTask PauseAsync(CancellationToken cancellationToken) {
            using var scope = new DisposableScope();
            _pauseScope = scope;
            var previousTimeScale = Time.timeScale;
            scope.ExpiredEvent += () => {
                Time.timeScale = previousTimeScale;
                _pauseScope = null;
                if (!cancellationToken.IsCancellationRequested) {
                    _userInputGateway.SetGameplayPaused(false);
                }
            };
            using var releaseOnDeactivate = cancellationToken.Register(scope.Dispose);
            Time.timeScale = 0.0f;
            _userInputGateway.SetGameplayPaused(true);

            while (await ShowDialogAsync(_pauseDialogNavigator.ShowAsync, cancellationToken)) {
                if (await ShowDialogAsync(ConfirmWithdrawalAsync, cancellationToken)) {
                    if (!_appNavigator.IsTransitioning) {
                        await _appNavigator.TransitionToSortieTopAsync();
                    }

                    return;
                }
            }
        }

        /// <summary>
        /// 表示中のダイアログだけが戻る入力で閉じるようにする
        /// </summary>
        /// <param name="showAsync">表示し、撤退が選ばれたかを返す操作</param>
        /// <param name="cancellationToken">バトルの入力受付期間を表すトークン</param>
        private async UniTask<bool> ShowDialogAsync(Func<CancellationToken, UniTask<bool>> showAsync,
            CancellationToken cancellationToken) {
            cancellationToken.ThrowIfCancellationRequested();
            using var dialogCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _dialogCancellation = dialogCancellation;
            try {
                var (canceled, selected) = await showAsync(dialogCancellation.Token).SuppressCancellationThrow();
                cancellationToken.ThrowIfCancellationRequested();
                return !canceled && selected;
            }
            finally {
                if (_dialogCancellation == dialogCancellation) {
                    _dialogCancellation = null;
                }
            }
        }

        /// <summary>
        /// 撤退後の行き先と戦績の扱いを説明し、確認を待つ
        /// </summary>
        /// <param name="cancellationToken">確認を中止するトークン</param>
        private UniTask<bool> ConfirmWithdrawalAsync(CancellationToken cancellationToken) =>
            _dialogNavigator.ShowMessageDialogAsync("作戦から撤退しますか？", "出撃準備に戻ります。\nこの戦闘は戦績に残りません。",
                decideText: "撤退する", cancelText: "キャンセル", cancellationToken: cancellationToken);
    }
}