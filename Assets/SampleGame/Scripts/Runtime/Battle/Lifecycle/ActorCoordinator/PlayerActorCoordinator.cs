using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.ActorSystem;
using SampleGame.Battle.Application;
using SampleGame.Battle.Presentation;
using SampleGame.Presentation;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SampleGame.Battle.Lifecycle {
    /// <summary>
    /// プレイヤー Actor の生成、表示更新、解放を管理する
    /// </summary>
    public sealed class PlayerActorCoordinator : IPlayerActorCoordinator, IDisposable {
        private readonly ActorManager<string> _actorManager = new();
        private readonly DisposableScope _updateScope = new();
        private readonly IActorAssetRepository _actorAssetRepository;
        private readonly Scene _sessionScene;
        private readonly AudioManager _audioManager;

        private bool _disposed;

        /// <summary>
        /// キャラクターのアセットと更新の登録先を受け取る
        /// </summary>
        /// <param name="actorAssetRepository">バトルセッションの Actor アセット Repository</param>
        /// <param name="scheduler">セッションで使用する更新スケジューラー</param>
        /// <param name="sessionScene">キャラクターの配置先となるバトルセッションのシーン</param>
        /// <param name="audioManager">アクションの SE 再生先</param>
        public PlayerActorCoordinator(IActorAssetRepository actorAssetRepository, UpdateScheduler scheduler, Scene sessionScene, AudioManager audioManager) {
            _actorAssetRepository = actorAssetRepository;
            _sessionScene = sessionScene;
            _audioManager = audioManager;
            scheduler.RegisterUpdate(UpdateOrder.View, _actorManager.TickView).RegisterTo(_updateScope);
            scheduler.RegisterUpdate(UpdateOrder.Body, _actorManager.TickBody).RegisterTo(_updateScope);
            scheduler.RegisterLateUpdate(LateUpdateOrder.Body, _actorManager.LateTickView).RegisterTo(_updateScope);
            scheduler.RegisterLateUpdate(LateUpdateOrder.Body, _actorManager.LateTickBody).RegisterTo(_updateScope);
        }

        /// <inheritdoc/>
        public bool TryGetPlayerViewPort(string playerId, out IPlayerActorViewPort viewPort) {
            viewPort = _actorManager.TryGetActor(playerId, out var actor) ? actor.GetPresenter<IPlayerActorViewPort>() : null;
            return viewPort != null;
        }

        /// <inheritdoc/>
        public async UniTask CreateAsync(string playerId, string assetKey, string dataKey, Pose spawn, CancellationToken cancellationToken) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(PlayerActorCoordinator));
            }

            if (string.IsNullOrWhiteSpace(playerId)) {
                throw new ArgumentException("A player ID is required.", nameof(playerId));
            }

            var prefabRequest = new CharacterPrefabAssetRequest(assetKey);
            var dataRequest = new BattleCharacterActorDataRequest(dataKey);
            if (!prefabRequest.IsValid || !dataRequest.IsValid) {
                throw new ArgumentException($"Invalid character asset keys: {assetKey}, {dataKey}");
            }

            cancellationToken.ThrowIfCancellationRequested();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _updateScope.Token);

            var (prefab, data) = await UniTask.WhenAll(_actorAssetRepository.LoadCharacterPrefabAsync(prefabRequest, cancellation.Token), _actorAssetRepository.LoadCharacterDataAsync(dataRequest, cancellation.Token));
            cancellation.Token.ThrowIfCancellationRequested();
            if (prefab == null || data == null) {
                throw new InvalidOperationException($"Could not load player assets: {prefabRequest.Address}, {dataRequest.Address}");
            }

            if (!_sessionScene.isLoaded) {
                throw new InvalidOperationException("The battle session scene must be loaded before creating the player.");
            }

            var view = new BattleCharacterActorView(data);
            var viewModel = new PlayerActorViewModel();
            var actor = _actorManager.CreateActor(playerId);
            var instance = Object.Instantiate(prefab, spawn.position, spawn.rotation);
            SceneManager.MoveGameObjectToScene(instance, _sessionScene);
            actor.SetBody(new ActorBody(instance, new ActorBody3DBuilder()));
            actor.SetViewModel(viewModel);
            actor.SetPresenter(new PlayerActorPresenter(view, viewModel, _audioManager));
            actor.SetView(view);
            actor.SetActive(true);
        }

        /// <inheritdoc/>
        public bool TryGetPlayerViewModelPort(string playerId, out IPlayerActorViewModelPort viewModelPort) {
            viewModelPort = _actorManager.TryGetActor(playerId, out var actor) ? actor.GetViewModel<IPlayerActorViewModelPort>() : null;
            return viewModelPort != null;
        }

        /// <inheritdoc/>
        public void Delete(string playerId) {
            if (_actorManager.TryGetActor(playerId, out var actor)) {
                var body = actor.Body;
                _actorManager.DeleteActor(playerId);
                body?.Dispose();
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            _updateScope.Dispose();
            foreach (var playerId in _actorManager.GetActorIds()) {
                Delete(playerId);
            }

            _actorManager.Dispose();
        }
    }
}
