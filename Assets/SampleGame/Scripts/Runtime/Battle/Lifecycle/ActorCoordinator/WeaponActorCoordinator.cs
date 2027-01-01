using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.ActorSystem;
using GameFramework.VfxSystem;
using SampleGame.Battle.Application;
using SampleGame.Battle.Presentation;
using SampleGame.Presentation;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SampleGame.Battle.Lifecycle {
    /// <summary>
    /// 武器 Actor の生成、表示更新、解放を管理する
    /// </summary>
    public sealed class WeaponActorCoordinator : IWeaponActorCoordinator, IDisposable {
        private readonly ActorManager<string> _actorManager = new();
        private readonly DisposableScope _updateScope = new();
        private readonly IActorAssetRepository _actorAssetRepository;
        private readonly Scene _sessionScene;
        private readonly VfxManager _vfxManager;
        private readonly AudioManager _audioManager;

        private bool _disposed;

        /// <summary>
        /// 武器のアセットと更新の登録先を受け取る
        /// </summary>
        /// <param name="actorAssetRepository">バトルセッションの Actor アセット Repository</param>
        /// <param name="scheduler">セッションで使用する更新スケジューラー</param>
        /// <param name="sessionScene">武器の配置先となるバトルセッションのシーン</param>
        /// <param name="vfxManager">発射エフェクトの再生先</param>
        /// <param name="audioManager">武器の効果音</param>
        public WeaponActorCoordinator(IActorAssetRepository actorAssetRepository, UpdateScheduler scheduler, Scene sessionScene, VfxManager vfxManager, AudioManager audioManager) {
            _actorAssetRepository = actorAssetRepository;
            _sessionScene = sessionScene;
            _vfxManager = vfxManager;
            _audioManager = audioManager;
            scheduler.RegisterUpdate(UpdateOrder.View, _actorManager.TickView).RegisterTo(_updateScope);
            scheduler.RegisterUpdate(UpdateOrder.Body, _actorManager.TickBody).RegisterTo(_updateScope);
            scheduler.RegisterLateUpdate(LateUpdateOrder.Body, _actorManager.LateTickView).RegisterTo(_updateScope);
            scheduler.RegisterLateUpdate(LateUpdateOrder.Body, _actorManager.LateTickBody).RegisterTo(_updateScope);
        }

        /// <inheritdoc/>
        public bool TryGetWeaponViewPort(string ownerId, out IWeaponActorViewPort viewPort) {
            viewPort = _actorManager.TryGetActor(ownerId, out var actor) ? actor.GetPresenter<IWeaponActorViewPort>() : null;
            return viewPort != null;
        }

        /// <inheritdoc/>
        public async UniTask CreateAsync(string ownerId, string assetKey, string dataKey, CancellationToken cancellationToken) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(WeaponActorCoordinator));
            }

            if (string.IsNullOrWhiteSpace(ownerId)) {
                throw new ArgumentException("A weapon owner ID is required.", nameof(ownerId));
            }

            var prefabRequest = new WeaponPrefabAssetRequest(assetKey);
            var dataRequest = new BattleWeaponActorDataRequest(dataKey);
            if (!prefabRequest.IsValid || !dataRequest.IsValid) {
                throw new ArgumentException($"Invalid weapon asset keys: {assetKey}, {dataKey}");
            }

            cancellationToken.ThrowIfCancellationRequested();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _updateScope.Token);

            var (prefab, data) = await UniTask.WhenAll(_actorAssetRepository.LoadWeaponPrefabAsync(prefabRequest, cancellation.Token), _actorAssetRepository.LoadWeaponDataAsync(dataRequest, cancellation.Token));
            cancellation.Token.ThrowIfCancellationRequested();
            if (prefab == null || data == null || data.BulletPrefab == null) {
                throw new InvalidOperationException($"Could not load weapon assets: {prefabRequest.Address}, {dataRequest.Address}");
            }

            if (!_sessionScene.isLoaded) {
                throw new InvalidOperationException("The battle session scene must be loaded before creating the weapon.");
            }

            if (!prefab.TryGetComponent<LocatorParts>(out var locators) || locators["muzzle"] == null) {
                throw new InvalidOperationException($"武器の銃口がありません。{prefabRequest.Address}");
            }

            var view = new BattleWeaponActorView(data);
            var viewModel = new WeaponActorViewModel();
            var actor = _actorManager.CreateActor(ownerId);
            var instance = Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(instance, _sessionScene);
            actor.SetBody(new ActorBody(instance, new ActorBody3DBuilder()));
            actor.SetViewModel(viewModel);
            actor.SetPresenter(new WeaponActorPresenter(view, viewModel, _audioManager, _vfxManager));
            actor.SetView(view);
            actor.SetActive(true);
        }

        /// <inheritdoc/>
        public bool TryGetWeaponViewModelPort(string ownerId, out IWeaponActorViewModelPort viewModelPort) {
            viewModelPort = _actorManager.TryGetActor(ownerId, out var actor) ? actor.GetViewModel<IWeaponActorViewModelPort>() : null;
            return viewModelPort != null;
        }

        /// <inheritdoc/>
        public void Delete(string ownerId) {
            if (_actorManager.TryGetActor(ownerId, out var actor)) {
                var body = actor.Body;
                _actorManager.DeleteActor(ownerId);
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
            foreach (var ownerId in _actorManager.GetActorIds()) {
                Delete(ownerId);
            }

            _actorManager.Dispose();
        }
    }
}
