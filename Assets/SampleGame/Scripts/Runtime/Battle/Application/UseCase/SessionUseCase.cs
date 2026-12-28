using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Application;
using SampleGame.Battle.DomainService;
using SampleGame.Core;
using VContainer;
using Position = System.Numerics.Vector3;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトル開始時にミッションを解決し、ステージ、プレイヤー、カメラ、中継機を用意する
    /// </summary>
    public sealed class SessionUseCase : IDisposable {
        /// <summary>プレイヤーのスポーン地点を示すステージ Locator キー</summary>
        private const string PlayerSpawnLocatorKey = "player_spawn";
        /// <summary>バトルで使用するカメラのアセットキー</summary>
        private const string BattleCameraAssetKey = "battle";

        private readonly EnemyActorProcessor _enemyActorProcessor;
        private readonly WeaponActorProcessor _weaponActorProcessor;
        private readonly IWeaponActorCoordinator _weaponActorCoordinator;
        private readonly List<string> _registeredCueSheetKeys = new();
        private string _battlePlayerId;

        [Inject]
        private IMasterRepository _masterRepository;
        [Inject]
        private IBattleConfigRepository _battleConfigRepository;
        [Inject]
        private ICueSheetRegistry _cueSheetRegistry;
        [Inject]
        private IStageActorCoordinator _stageActorCoordinator;
        [Inject]
        private IPlayerActorCoordinator _playerActorCoordinator;
        [Inject]
        private ICameraActorCoordinator _cameraActorCoordinator;
        [Inject]
        private BattleDomainService _battleDomainService;
        [Inject]
        private BattleProgressDomainService _battleProgressDomainService;
        [Inject]
        private IActorAssetRepository _actorAssetRepository;
        [Inject]
        private IRelayActorCoordinator _relayActorCoordinator;
        [Inject]
        private IBattleEffectViewPort _battleEffectViewPort;
        [Inject]
        private IUserInputGateway _userInputGateway;
        [Inject]
        private IPlayerContactSensorGateway _playerContactSensorGateway;
        [Inject]
        private IAppNavigator _appNavigator;

        /// <summary>
        /// 敵機と主武器の表示、接触判定に使う操作先を受け取る
        /// </summary>
        /// <param name="enemyActorCoordinator">敵機の管理先</param>
        /// <param name="weaponActorCoordinator">主武器の管理先</param>
        /// <param name="weaponSensorGateway">武器の接触判定</param>
        /// <param name="projectileViewPort">飛翔体の表示先</param>
        public SessionUseCase(IEnemyActorCoordinator enemyActorCoordinator, IWeaponActorCoordinator weaponActorCoordinator, IWeaponSensorGateway weaponSensorGateway, IProjectileViewPort projectileViewPort) {
            _enemyActorProcessor = new EnemyActorProcessor(enemyActorCoordinator, weaponSensorGateway);
            _weaponActorProcessor = new WeaponActorProcessor(weaponActorCoordinator, weaponSensorGateway, projectileViewPort);
            _weaponActorCoordinator = weaponActorCoordinator;
        }

        /// <summary>
        /// 確定したミッションのステージ、プレイヤー、カメラ、中継機を読み込む
        /// </summary>
        /// <param name="plan">確定した出撃条件</param>
        /// <param name="directPlay">シーンを直接再生するときの出撃条件</param>
        /// <param name="cancellationToken">読み込みを中止するトークン</param>
        public async UniTask LoadAsync(SortiePlan plan, BattleDirectPlayDto? directPlay, CancellationToken cancellationToken) {
            _battleDomainService.ClearBattle();
            await _battleConfigRepository.LoadAsync(cancellationToken);
            var config = _battleConfigRepository.Config;
            await RegisterCueSheetAsync(config.MusicCueSheetKey, cancellationToken);
            foreach (var key in config.EffectCueSheetKeys) {
                await RegisterCueSheetAsync(key, cancellationToken);
            }
            _battleEffectViewPort.Prepare(config);
            await _masterRepository.LoadAsync(cancellationToken);

            if (directPlay is { } settings) {
                plan = CreateDirectPlayPlan(settings);
            }

            var mission = _masterRepository.FindBattleMission(plan.MissionId);
            if (mission == null || string.IsNullOrWhiteSpace(mission.BattleStageId)) {
                throw new InvalidOperationException($"ミッションの出撃先が設定されていません: {plan.MissionId}");
            }

            var stage = _masterRepository.FindBattleStage(mission.BattleStageId);
            if (stage == null || string.IsNullOrWhiteSpace(stage.AssetKey)) {
                throw new InvalidOperationException($"ステージのアセットキーが設定されていません: {mission.BattleStageId}");
            }

            var loadout = _masterRepository.FindBattleLoadout(plan.BattleLoadoutId)
                ?? throw new InvalidOperationException($"兵科が見つかりません: {plan.BattleLoadoutId}");
            _battlePlayerId = loadout.BattlePlayerId;
            var player = _masterRepository.FindBattlePlayer(_battlePlayerId);
            if (player == null || string.IsNullOrWhiteSpace(player.AssetKey) || string.IsNullOrWhiteSpace(player.DataKey)) {
                throw new InvalidOperationException($"プレイヤーのアセットキーまたはデータキーが設定されていません: {_battlePlayerId}");
            }

            await _stageActorCoordinator.CreateAsync(stage.AssetKey, cancellationToken);
            if (!_stageActorCoordinator.TryGetStageViewPort(out var stageViewPort) || !stageViewPort.TryGetLocatorPose(PlayerSpawnLocatorKey, out var playerSpawn)) {
                throw new InvalidOperationException($"ステージにプレイヤーのスポーン地点がありません: {stage.Id}");
            }

            await _playerActorCoordinator.CreateAsync(player.Id, player.AssetKey, player.DataKey, playerSpawn, cancellationToken);
            await _cameraActorCoordinator.CreateAsync(BattleActorIds.Camera, BattleCameraAssetKey, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (!_playerActorCoordinator.TryGetPlayerViewPort(player.Id, out var playerViewPort) ||
                !_cameraActorCoordinator.TryGetCameraViewPort(BattleActorIds.Camera, out var cameraViewPort)) {
                throw new InvalidOperationException("プレイヤーまたはカメラの ViewPort を取得できませんでした。");
            }

            cameraViewPort.SetFollowTarget(playerViewPort.GetCameraTarget());
            _battleDomainService.InitializeBattle(mission, stage, player);
            await PrepareBattleProgressAsync(plan, mission, playerViewPort, stageViewPort, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            var relay = _battleProgressDomainService.State.Relay;
            _relayActorCoordinator.Create(BattleActorIds.Relay, new UnityEngine.Vector3(relay.X, relay.Y, relay.Z));
        }

        /// <summary>
        /// ステージの表示に切り替え、バトル中の入力受付を開始する
        /// </summary>
        public void Activate() {
            _stageActorCoordinator.Activate();
            if (_playerActorCoordinator.TryGetPlayerViewModelPort(_battlePlayerId, out var playerViewModelPort)) {
                playerViewModelPort.SetBodyActive(true);
            }

            if (_playerActorCoordinator.TryGetPlayerViewPort(_battlePlayerId, out var playerViewPort)) {
                _playerContactSensorGateway.Enable(playerViewPort.GetBodyTransform());
            }

            _relayActorCoordinator.SetActive(BattleActorIds.Relay, true);
            _battleEffectViewPort.StartMusic();
            _userInputGateway.Enable();
        }

        /// <summary>
        /// バトル中の入力受付を終了し、表示を切り替える前のシーンを復元する
        /// </summary>
        public void Deactivate() {
            _userInputGateway.Disable();
            _weaponActorProcessor.Hide(_battlePlayerId);
            _battleEffectViewPort.Clear();
            _enemyActorProcessor.Hide();
            _relayActorCoordinator.SetActive(BattleActorIds.Relay, false);
            _playerContactSensorGateway.Disable();
            if (_playerActorCoordinator.TryGetPlayerViewModelPort(_battlePlayerId, out var playerViewModelPort)) {
                playerViewModelPort.SetBodyActive(false);
            }

            _stageActorCoordinator.Deactivate();
        }

        /// <summary>
        /// 中継機、カメラ、武器、プレイヤー、ステージ、バトルのモデルを解放する
        /// </summary>
        public void Unload() {
            _relayActorCoordinator.Delete(BattleActorIds.Relay);
            _cameraActorCoordinator.Delete(BattleActorIds.Camera);
            if (_battlePlayerId != null) {
                _weaponActorProcessor.Hide(_battlePlayerId);
                _weaponActorCoordinator.Delete(_battlePlayerId);
                _playerActorCoordinator.Delete(_battlePlayerId);
                _battlePlayerId = null;
            }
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

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            foreach (var key in _registeredCueSheetKeys) {
                _cueSheetRegistry.Unregister(key);
            }
            _registeredCueSheetKeys.Clear();
        }

        /// <summary>
        /// 直接再生の設定から未強化の装備を解決する
        /// </summary>
        /// <param name="settings">シーンに設定された出撃条件</param>
        private SortiePlan CreateDirectPlayPlan(BattleDirectPlayDto settings) {
            var weapon = _masterRepository.FindBaseEquipment(settings.WeaponId);
            if (weapon == null || weapon.RoleId != settings.BattleLoadoutId) {
                throw new InvalidOperationException($"兵科 {settings.BattleLoadoutId} に装備できない武器です: {settings.WeaponId}");
            }

            return new SortiePlan(settings.MissionId, settings.BattleLoadoutId, settings.Difficulty, weapon);
        }

        /// <summary>
        /// セッションが使用するキューシートを登録する
        /// </summary>
        /// <param name="assetKey">キューシートのアセットキー</param>
        /// <param name="cancellationToken">登録のキャンセル</param>
        private async UniTask RegisterCueSheetAsync(string assetKey, CancellationToken cancellationToken) {
            await _cueSheetRegistry.RegisterAsync(assetKey, cancellationToken);
            _registeredCueSheetKeys.Add(assetKey);
        }

        /// <summary>
        /// 出撃位置に合わせて防衛戦を開始する
        /// </summary>
        /// <param name="plan">出撃条件</param>
        /// <param name="mission">出撃先の任務</param>
        /// <param name="player">装備するプレイヤー</param>
        /// <param name="stage">防衛地点と進入口を提供するステージ</param>
        /// <param name="cancellationToken">セッション終了時の取り消しトークン</param>
        private async UniTask PrepareBattleProgressAsync(SortiePlan plan, IBattleMissionMaster mission, IPlayerActorViewPort player, IStageActorViewPort stage, CancellationToken cancellationToken) {
            var loadout = _masterRepository.FindBattleLoadout(plan.BattleLoadoutId) ?? throw new InvalidOperationException($"標準装備がありません: {plan.BattleLoadoutId}");
            var weapon = plan.Weapon;
            var definition = _masterRepository.FindBattleWeapon(plan.WeaponId);
            if (weapon == null || definition == null || weapon.RoleId != loadout.Id || definition.RoleId != loadout.Id ||
                weapon.IsLaser != definition.IsLaser || weapon.DataKey != definition.DataKey || weapon.AssetKey != definition.AssetKey) {
                throw new InvalidOperationException($"兵科 {loadout.Id} に装備できない武器です。{plan.WeaponId}");
            }
            var striker = GetEnemyMaster(mission.StrikerBattleEnemyId);
            var sniper = GetEnemyMaster(mission.SniperBattleEnemyId);
            var commander = GetEnemyMaster(mission.CommanderBattleEnemyId);
            await UniTask.WhenAll(
                _weaponActorProcessor.EquipAsync(_battlePlayerId, weapon, player.GetBodyTransform(), cancellationToken),
                _enemyActorProcessor.PrepareAsync(_actorAssetRepository, striker, cancellationToken),
                _enemyActorProcessor.PrepareAsync(_actorAssetRepository, sniper, cancellationToken),
                _enemyActorProcessor.PrepareAsync(_actorAssetRepository, commander, cancellationToken));
            cancellationToken.ThrowIfCancellationRequested();
            var roster = new BattleRoster(loadout, weapon, striker, sniper, commander, weapon.Laser);
            var approaches = new[] { ReadPosition("approach_front"), ReadPosition("approach_right"), ReadPosition("approach_left") };
            _battleProgressDomainService.Start(plan, roster, ReadPosition("relay"), approaches);

            Position ReadPosition(string key) {
                if (!stage.TryGetLocatorPose(key, out var pose)) {
                    throw new InvalidOperationException($"防衛戦のロケーターがありません: {key}");
                }

                return new Position(pose.position.x, pose.position.y, pose.position.z);
            }
        }

        /// <summary>
        /// 出撃する敵機のマスターを取得する
        /// </summary>
        /// <param name="id">敵機マスターの ID</param>
        private IBattleEnemyMaster GetEnemyMaster(string id) => _masterRepository.FindBattleEnemy(id) ?? throw new InvalidOperationException($"敵機がありません。{id}");
    }
}
