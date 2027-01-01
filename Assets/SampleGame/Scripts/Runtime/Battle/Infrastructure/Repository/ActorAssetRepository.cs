using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework.ActorSystem;
using GameFramework.AssetSystem;
using SampleGame.Battle.Application;
using SampleGame.Infrastructure;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// バトルセッションの間、読み込んだActorデータとステージシーンを保持する
    /// </summary>
    public sealed class ActorAssetRepository : IActorAssetRepository, IDisposable {
        private readonly SimpleAssetStorage _assetStorage = new(AssetUtility.CreateAssetLoaders());
        private readonly SimpleSceneStorage _sceneStorage = new(AssetUtility.CreateSceneLoaders());

        private ISceneProcess _stageSceneProcess;
        private BattleStageSceneRequest _stageSceneRequest;
        private bool _unloadRequested;
        private bool _disposed;

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            _stageSceneProcess = null;
            _stageSceneRequest = default;
            _unloadRequested = false;
            _sceneStorage.Dispose();
            _assetStorage.Dispose();
        }

        /// <inheritdoc/>
        public async UniTask<GameObject> LoadStageBodyRootAsync(BattleStageSceneRequest request, CancellationToken cancellationToken = default) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(ActorAssetRepository));
            }

            if (!request.IsValid || !request.ActivateOnLoad) {
                throw new ArgumentException("An active stage scene is required.", nameof(request));
            }

            if (_stageSceneProcess != null || SceneManager.GetSceneByPath(request.Address).IsValid()) {
                throw new InvalidOperationException("A stage scene is already loading, loaded, or being unloaded.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            var process = _sceneStorage.LoadAsync(request);
            _stageSceneRequest = request;
            _stageSceneProcess = process;

            await UniTask.WaitUntil(() => process.IsDone);
            if (!ReferenceEquals(_stageSceneProcess, process)) {
                throw new OperationCanceledException("The stage scene was released before loading completed.");
            }

            if (_unloadRequested || cancellationToken.IsCancellationRequested) {
                ReleaseStageScene();
                cancellationToken.ThrowIfCancellationRequested();
                throw new OperationCanceledException("The stage scene was released before loading completed.");
            }

            var scene = process.Scene;
            var error = process.Exception;
            if (error != null || !scene.IsValid() || !scene.isLoaded) {
                ReleaseStageScene();
                throw new InvalidOperationException($"Could not load stage scene '{request.Address}'.", error);
            }

            var root = FindBodyRoot(scene);
            if (root == null) {
                ReleaseStageScene();
                throw new InvalidOperationException($"Stage scene '{request.Address}' must have exactly one root with {nameof(ActorBodyRoot)}.");
            }

            return root;
        }

        /// <inheritdoc/>
        public void UnloadStageScene(BattleStageSceneRequest request) {
            if (_stageSceneProcess == null || _stageSceneRequest.Address != request.Address) {
                return;
            }

            if (!_stageSceneProcess.IsDone) {
                _unloadRequested = true;
                return;
            }

            ReleaseStageScene();
        }

        /// <inheritdoc/>
        public UniTask<BattleStageActorData> LoadStageDataAsync(BattleStageActorDataRequest request, CancellationToken cancellationToken = default) {
            return _assetStorage.LoadAsync<BattleStageActorData>(request.Address, cancellationToken);
        }

        /// <inheritdoc/>
        public UniTask<BattleCharacterActorData> LoadCharacterDataAsync(BattleCharacterActorDataRequest request, CancellationToken cancellationToken = default) {
            return _assetStorage.LoadAsync<BattleCharacterActorData>(request.Address, cancellationToken);
        }

        /// <inheritdoc/>
        public UniTask<GameObject> LoadCharacterPrefabAsync(CharacterPrefabAssetRequest request, CancellationToken cancellationToken = default) {
            return _assetStorage.LoadAsync<GameObject>(request.Address, cancellationToken);
        }

        /// <inheritdoc/>
        public UniTask<GameObject> LoadEnemyPrefabAsync(EnemyPrefabAssetRequest request, CancellationToken cancellationToken = default) {
            return _assetStorage.LoadAsync<GameObject>(request.Address, cancellationToken);
        }

        /// <inheritdoc/>
        public UniTask<BattleWeaponActorData> LoadWeaponDataAsync(BattleWeaponActorDataRequest request, CancellationToken cancellationToken = default) {
            return _assetStorage.LoadAsync<BattleWeaponActorData>(request.Address, cancellationToken);
        }

        /// <inheritdoc/>
        public UniTask<GameObject> LoadWeaponPrefabAsync(WeaponPrefabAssetRequest request, CancellationToken cancellationToken = default) {
            return _assetStorage.LoadAsync<GameObject>(request.Address, cancellationToken);
        }

        /// <inheritdoc/>
        public UniTask<GameObject> LoadCameraPrefabAsync(CameraPrefabAssetRequest request, CancellationToken cancellationToken = default) {
            return _assetStorage.LoadAsync<GameObject>(request.Address, cancellationToken);
        }

        /// <summary>
        /// ロードしたステージシーンの所有権を解放する
        /// </summary>
        private void ReleaseStageScene() {
            var request = _stageSceneRequest;
            _stageSceneProcess = null;
            _stageSceneRequest = default;
            _unloadRequested = false;
            _sceneStorage.Unload(request);
        }

        /// <summary>
        /// ActorBodyRootを持つ唯一のシーンルートを取得する
        /// </summary>
        /// <param name="scene">ステージシーン</param>
        /// <returns>ルートが一意に決まる場合はFieldルート、それ以外はnull</returns>
        private GameObject FindBodyRoot(Scene scene) {
            GameObject fieldRoot = null;
            foreach (var root in scene.GetRootGameObjects()) {
                if (!root.TryGetComponent<ActorBodyRoot>(out _)) {
                    continue;
                }

                if (fieldRoot != null) {
                    return null;
                }

                fieldRoot = root;
            }

            return fieldRoot;
        }
    }
}
