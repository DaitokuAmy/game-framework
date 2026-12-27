using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Application;
using SampleGame.Battle.DomainService;
using SampleGame.Core;
using VContainer;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトル開始時にミッションを解決し、ステージ、プレイヤー、カメラを用意する
    /// </summary>
    public sealed class SessionUseCase {
        /// <summary>バトル開始時に選択するプレイヤーマスターの ID</summary>
        private const string BattlePlayerId = "player_001";
        /// <summary>プレイヤーのスポーン地点を示すステージ Locator キー</summary>
        private const string PlayerSpawnLocatorKey = "player_spawn";
        /// <summary>バトルで使用するカメラ Actor の ID</summary>
        internal const string BattleCameraId = "battle";
        /// <summary>バトルで使用するカメラのアセットキー</summary>
        private const string BattleCameraAssetKey = "battle";

        [Inject]
        private IMasterRepository _masterRepository;
        [Inject]
        private IStageActorCoordinator _stageActorCoordinator;
        [Inject]
        private IPlayerActorCoordinator _playerActorCoordinator;
        [Inject]
        private ICameraActorCoordinator _cameraActorCoordinator;
        [Inject]
        private BattleDomainService _battleDomainService;
        [Inject]
        private DefenseUseCase _defenseUseCase;
        [Inject]
        private IUserInputGateway _userInputGateway;
        [Inject]
        private IPlayerContactSensorGateway _playerContactSensorGateway;
        [Inject]
        private IAppNavigator _appNavigator;

        /// <summary>
        /// 確定したミッションのステージ、プレイヤー、カメラを読み込む
        /// </summary>
        /// <param name="plan">確定した出撃条件</param>
        /// <param name="cancellationToken">読み込みを中止するトークン</param>
        public async UniTask LoadAsync(SortiePlan plan, CancellationToken cancellationToken) {
            _battleDomainService.ClearBattle();
            await _masterRepository.LoadAsync(cancellationToken);

            var mission = _masterRepository.FindBattleMission(plan.MissionId);
            if (mission == null || string.IsNullOrWhiteSpace(mission.BattleStageId)) {
                throw new InvalidOperationException($"ミッションの出撃先が設定されていません: {plan.MissionId}");
            }

            var stage = _masterRepository.FindBattleStage(mission.BattleStageId);
            if (stage == null || string.IsNullOrWhiteSpace(stage.AssetKey)) {
                throw new InvalidOperationException($"ステージのアセットキーが設定されていません: {mission.BattleStageId}");
            }

            var player = _masterRepository.FindBattlePlayer(BattlePlayerId);
            if (player == null || string.IsNullOrWhiteSpace(player.AssetKey) || string.IsNullOrWhiteSpace(player.DataKey)) {
                throw new InvalidOperationException($"プレイヤーのアセットキーまたはデータキーが設定されていません: {BattlePlayerId}");
            }

            await _stageActorCoordinator.CreateAsync(stage.AssetKey, cancellationToken);
            if (!_stageActorCoordinator.TryGetStageViewPort(out var stageViewPort) || !stageViewPort.TryGetLocatorPose(PlayerSpawnLocatorKey, out var playerSpawn)) {
                throw new InvalidOperationException($"ステージにプレイヤーのスポーン地点がありません: {stage.Id}");
            }

            await _playerActorCoordinator.CreateAsync(player.Id, player.AssetKey, player.DataKey, playerSpawn, cancellationToken);
            await _cameraActorCoordinator.CreateAsync(BattleCameraId, BattleCameraAssetKey, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (!_playerActorCoordinator.TryGetPlayerViewPort(player.Id, out var playerViewPort) ||
                !_cameraActorCoordinator.TryGetCameraViewPort(BattleCameraId, out var cameraViewPort)) {
                throw new InvalidOperationException("プレイヤーまたはカメラの ViewPort を取得できませんでした。");
            }

            cameraViewPort.SetFollowTarget(playerViewPort.GetCameraTarget());
            _battleDomainService.InitializeBattle(mission, stage, player);
            _defenseUseCase.Start(plan, playerViewPort.GetBodyTransform(), stage);
        }

        /// <summary>
        /// ステージの表示に切り替え、バトル中の入力受付を開始する
        /// </summary>
        public void Activate() {
            _stageActorCoordinator.Activate();
            if (_playerActorCoordinator.TryGetPlayerViewModelPort(BattlePlayerId, out var playerViewModelPort)) {
                playerViewModelPort.SetBodyActive(true);
            }

            if (_playerActorCoordinator.TryGetPlayerViewPort(BattlePlayerId, out var playerViewPort)) {
                _playerContactSensorGateway.Enable(playerViewPort.GetBodyTransform());
            }

            _userInputGateway.Enable();
        }

        /// <summary>
        /// バトル中の入力受付を終了し、表示を切り替える前のシーンを復元する
        /// </summary>
        public void Deactivate() {
            _userInputGateway.Disable();
            _defenseUseCase.Hide();
            _playerContactSensorGateway.Disable();
            if (_playerActorCoordinator.TryGetPlayerViewModelPort(BattlePlayerId, out var playerViewModelPort)) {
                playerViewModelPort.SetBodyActive(false);
            }

            _stageActorCoordinator.Deactivate();
        }

        /// <summary>
        /// カメラ、プレイヤー、ステージ、バトルのモデルを解放する
        /// </summary>
        public void Unload() {
            _cameraActorCoordinator.Delete(BattleCameraId);
            _playerActorCoordinator.Delete(BattlePlayerId);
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
