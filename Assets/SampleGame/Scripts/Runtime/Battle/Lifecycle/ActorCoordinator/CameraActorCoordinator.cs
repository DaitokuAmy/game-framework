using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.ActorSystem;
using GameFramework.CameraSystem;
using Sample.Presentation;
using SampleGame.Battle.Application;
using SampleGame.Battle.Presentation;
using SampleGameEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SampleGame.Battle.Lifecycle {
    /// <summary>
    /// バトルカメラ Actor の生成、後更新、解放を管理する
    /// </summary>
    public sealed class CameraActorCoordinator : ICameraActorCoordinator, IDisposable {
        private readonly ActorManager<string> _actorManager = new();
        private readonly DisposableScope _updateScope = new();
        private readonly IActorAssetRepository _actorAssetRepository;
        private readonly Scene _sessionScene;

        private bool _disposed;

        /// <summary>
        /// カメラのアセットと後更新の登録先を受け取る
        /// </summary>
        /// <param name="actorAssetRepository">バトルセッションの Actor アセット Repository</param>
        /// <param name="scheduler">セッションで使用する更新スケジューラー</param>
        /// <param name="sessionScene">カメラの配置先となるバトルセッションのシーン</param>
        public CameraActorCoordinator(IActorAssetRepository actorAssetRepository, UpdateScheduler scheduler, Scene sessionScene) {
            _actorAssetRepository = actorAssetRepository;
            _sessionScene = sessionScene;
            scheduler.RegisterLateUpdate(LateUpdateOrder.Camera, LateTick).RegisterTo(_updateScope);
        }

        /// <inheritdoc/>
        public async UniTask CreateAsync(string cameraId, string assetKey, CancellationToken cancellationToken) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(CameraActorCoordinator));
            }

            if (string.IsNullOrWhiteSpace(cameraId)) {
                throw new ArgumentException("A camera ID is required.", nameof(cameraId));
            }

            var request = new CameraPrefabAssetRequest(assetKey);
            if (!request.IsValid) {
                throw new ArgumentException("A camera asset key is required.", nameof(assetKey));
            }

            cancellationToken.ThrowIfCancellationRequested();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _updateScope.Token);
            var prefab = await _actorAssetRepository.LoadCameraPrefabAsync(request, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (prefab == null || !prefab.TryGetComponent<CinemachineBodyComponent>(out _)) {
                throw new InvalidOperationException($"Could not load a camera prefab with {nameof(CinemachineBodyComponent)}: {request.Address}");
            }

            if (!_sessionScene.isLoaded) {
                throw new InvalidOperationException("The battle session scene must be loaded before creating the camera.");
            }

            var actor = _actorManager.CreateActor(cameraId);
            var instance = Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(instance, _sessionScene);
            var view = new BattleCameraActorView();
            actor.SetBody(new ActorBody(instance));
            actor.SetPresenter(new CameraActorPresenter(view));
            actor.SetView(view);
            actor.SetActive(true);
        }

        /// <inheritdoc/>
        public bool TryGetCameraViewPort(string cameraId, out ICameraActorViewPort viewPort) {
            viewPort = _actorManager.TryGetActor(cameraId, out var actor) ? actor.GetPresenter<ICameraActorViewPort>() : null;
            return viewPort != null;
        }

        /// <inheritdoc/>
        public void Delete(string cameraId) {
            if (_actorManager.TryGetActor(cameraId, out var actor)) {
                var body = actor.Body;
                _actorManager.DeleteActor(cameraId);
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
            foreach (var cameraId in _actorManager.GetActorIds()) {
                Delete(cameraId);
            }

            _actorManager.Dispose();
        }

        /// <summary>
        /// 追従点の反映後にカメラ Body を更新する
        /// </summary>
        private void LateTick() {
            _actorManager.LateTickPresenter(UnityEngine.Time.deltaTime);
            _actorManager.LateTickBody();
        }
    }
}
