using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Application;
using SampleGame.Battle.DomainService;
using VContainer;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトル開始時にミッションからステージを解決し、Stage Actor を用意する
    /// </summary>
    public sealed class SessionUseCase {
        [Inject]
        private IMasterRepository _masterRepository;
        [Inject]
        private IStageActorCoordinator _stageActorCoordinator;
        [Inject]
        private BattleDomainService _battleDomainService;
        [Inject]
        private IUserInputGateway _userInputGateway;
        [Inject]
        private IAppNavigator _appNavigator;

        /// <summary>
        /// 確定したミッションのステージを読み込む
        /// </summary>
        /// <param name="missionId">確定したミッションの ID</param>
        /// <param name="cancellationToken">読み込みを中止するトークン</param>
        public async UniTask LoadAsync(string missionId, CancellationToken cancellationToken) {
            _battleDomainService.ClearBattle();
            await _masterRepository.LoadAsync(cancellationToken);

            var mission = _masterRepository.FindBattleMission(missionId);
            if (mission == null || string.IsNullOrWhiteSpace(mission.BattleStageId)) {
                throw new InvalidOperationException($"ミッションの出撃先が設定されていません: {missionId}");
            }

            var stage = _masterRepository.FindBattleStage(mission.BattleStageId);
            if (stage == null || string.IsNullOrWhiteSpace(stage.AssetKey)) {
                throw new InvalidOperationException($"ステージのアセットキーが設定されていません: {mission.BattleStageId}");
            }

            await _stageActorCoordinator.CreateAsync(stage.AssetKey, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            _battleDomainService.InitializeBattle(mission, stage);
        }

        /// <summary>
        /// ステージの表示に切り替え、バトル中の入力受付を開始する
        /// </summary>
        public void Activate() {
            _stageActorCoordinator.Activate();
            _userInputGateway.Enable();
        }

        /// <summary>
        /// バトル中の入力受付を終了し、表示を切り替える前のシーンを復元する
        /// </summary>
        public void Deactivate() {
            _userInputGateway.Disable();
            _stageActorCoordinator.Deactivate();
        }

        /// <summary>
        /// ステージとバトルのモデルを解放する
        /// </summary>
        public void Unload() {
            _stageActorCoordinator.Delete();
            _battleDomainService.ClearBattle();
        }

        /// <summary>
        /// 遷移中であれば入力を無視し、それ以外は出撃トップに戻る
        /// </summary>
        public void Back() {
            if (!_appNavigator.IsTransitioning) {
                _appNavigator.TransitionToSortieTopAsync().Forget();
            }
        }
    }
}
