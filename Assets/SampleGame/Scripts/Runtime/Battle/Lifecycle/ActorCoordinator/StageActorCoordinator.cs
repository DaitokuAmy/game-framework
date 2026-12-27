using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework.ActorSystem;
using GameFramework;
using SampleGame.Battle.Application;
using SampleGame.Battle.Presentation;
using SampleGameEngine;
using UnityEngine.SceneManagement;

namespace SampleGame.Battle.Lifecycle {
    /// <summary>
    /// ステージシーンの読み込みとステージActorの生存期間を管理する
    /// </summary>
    public sealed class StageActorCoordinator : IStageActorCoordinator, IDisposable {
        /// <summary>専用Manager内のステージActorの識別子</summary>
        private const int StageActorId = 1;

        private readonly ActorManager<int> _actorManager = new();
        private readonly IActorAssetRepository _actorAssetRepository;

        private BattleStageSceneRequest _sceneRequest;
        private CancellationTokenSource _creationCancellation;
        private ActorBody _actorBody;
        private Scene _previousActiveScene;
        private Scene _activeStageScene;
        private bool _disposed;

        /// <summary>
        /// ステージのシーンを保持するRepositoryを受け取る
        /// </summary>
        /// <param name="actorAssetRepository">バトルセッションのActorアセットRepository</param>
        public StageActorCoordinator(IActorAssetRepository actorAssetRepository) {
            _actorAssetRepository = actorAssetRepository;
        }

        /// <inheritdoc/>
        public bool TryGetStageViewPort(out IStageActorViewPort viewPort) {
            viewPort = _actorManager.TryGetActor(StageActorId, out var actor) ? actor.GetPresenter<IStageActorViewPort>() : null;
            return viewPort != null;
        }

        /// <inheritdoc/>
        public async UniTask CreateAsync(string stageAssetKey, CancellationToken cancellationToken = default) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(StageActorCoordinator));
            }

            if (_creationCancellation != null || _actorBody != null) {
                throw new InvalidOperationException("Delete the current stage before creating another stage.");
            }

            if (string.IsNullOrWhiteSpace(stageAssetKey)) {
                throw new ArgumentException("A stage asset key is required.", nameof(stageAssetKey));
            }

            cancellationToken.ThrowIfCancellationRequested();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            using var creationScope = new DisposableScope();
            _creationCancellation = cancellation;
            creationScope.ExpiredEvent += () => _creationCancellation = null;

            var request = new BattleStageSceneRequest(stageAssetKey);
            var root = await _actorAssetRepository.LoadStageBodyRootAsync(request, cancellation.Token);
            if (cancellation.IsCancellationRequested) {
                _actorAssetRepository.UnloadStageScene(request);
                cancellation.Token.ThrowIfCancellationRequested();
            }

            _sceneRequest = request;
            _actorBody = new ActorBody(root);
            var actor = _actorManager.CreateActor(StageActorId);
            actor.SetBody(_actorBody);
            var viewModel = new BattleStageActorViewModel();
            var view = new BattleStageActorView();
            actor.SetViewModel(viewModel);
            actor.SetPresenter(new StageActorPresenter(view, viewModel));
            actor.SetView(view);
            actor.SetActive(true);
        }

        /// <inheritdoc/>
        public void Activate() {
            var stageScene = _actorBody.GameObject.scene;
            var activeScene = SceneManager.GetActiveScene();
            if (activeScene != stageScene) {
                _previousActiveScene = activeScene;
                _activeStageScene = stageScene;
                SceneManager.SetActiveScene(stageScene);
            }
        }

        /// <inheritdoc/>
        public void Deactivate() {
            var previousScene = _previousActiveScene;
            var stageScene = _activeStageScene;
            _previousActiveScene = default;
            _activeStageScene = default;
            if (previousScene.isLoaded && SceneManager.GetActiveScene() == stageScene) {
                SceneManager.SetActiveScene(previousScene);
            }
        }

        /// <inheritdoc/>
        public void Delete() {
            _creationCancellation?.Cancel();
            if (_actorBody == null) {
                return;
            }

            Deactivate();
            var request = _sceneRequest;
            _sceneRequest = default;
            _actorManager.DeleteActor(StageActorId);
            _actorBody.Dispose();
            _actorBody = null;
            _actorAssetRepository.UnloadStageScene(request);
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            Delete();
            _actorManager.Dispose();
        }
    }
}
