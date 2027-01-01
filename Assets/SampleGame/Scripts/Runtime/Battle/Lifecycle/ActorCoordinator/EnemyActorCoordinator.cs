using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.ActorSystem;
using GameFramework.VfxSystem;
using SampleGame.Battle.Application;
using SampleGame.Battle.Presentation;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SampleGame.Battle.Lifecycle {
    /// <summary>
    /// 敵機 Actor の生成、表示更新、解放を管理する
    /// </summary>
    public sealed class EnemyActorCoordinator : IEnemyActorCoordinator, IDisposable {
        private readonly ActorManager<int> _actorManager = new();
        private readonly DisposableScope _updateScope = new();
        private readonly Scene _sessionScene;
        private readonly VfxManager _vfxManager;
        private readonly IBattleConfigRepository _battleConfigRepository;
        private readonly Dictionary<string, GameObject> _prefabs = new();
        private readonly Dictionary<string, Stack<ActorBody>> _availableBodies = new();

        private bool _disposed;

        /// <summary>
        /// 敵機の更新と配置の登録先を受け取る
        /// </summary>
        /// <param name="scheduler">セッションで使用する更新スケジューラー</param>
        /// <param name="sessionScene">敵機の配置先となるバトルセッションのシーン</param>
        /// <param name="vfxManager">着弾予告の再生先</param>
        /// <param name="battleConfigRepository">着弾予告のPrefabを提供するRepository</param>
        public EnemyActorCoordinator(UpdateScheduler scheduler, Scene sessionScene, VfxManager vfxManager, IBattleConfigRepository battleConfigRepository) {
            _sessionScene = sessionScene;
            _vfxManager = vfxManager;
            _battleConfigRepository = battleConfigRepository;
            scheduler.RegisterUpdate(UpdateOrder.View, _actorManager.TickView).RegisterTo(_updateScope);
            scheduler.RegisterUpdate(UpdateOrder.Body, _actorManager.TickBody).RegisterTo(_updateScope);
            scheduler.RegisterLateUpdate(LateUpdateOrder.Body, _actorManager.LateTickView).RegisterTo(_updateScope);
            scheduler.RegisterLateUpdate(LateUpdateOrder.Body, _actorManager.LateTickBody).RegisterTo(_updateScope);
        }

        /// <inheritdoc/>
        public void RegisterPrefab(string assetKey, GameObject prefab) {
            _prefabs[assetKey] = prefab;
        }

        /// <inheritdoc/>
        public IEnemyActorViewPort Create(int enemyId, string assetKey) {
            if (!_availableBodies.TryGetValue(assetKey, out var pool)) {
                pool = new Stack<ActorBody>();
                _availableBodies.Add(assetKey, pool);
            }

            if (!pool.TryPop(out var body)) {
                var instance = Object.Instantiate(_prefabs[assetKey]);
                SceneManager.MoveGameObjectToScene(instance, _sessionScene);
                body = new ActorBody(instance, new ActorBody3DBuilder());
            }

            var view = new BattleEnemyActorView();
            var viewModel = new EnemyActorViewModel(assetKey);
            var presenter = new EnemyActorPresenter(view, viewModel, _vfxManager, _battleConfigRepository.Config.ImpactWarningPrefab);
            var actor = _actorManager.CreateActor(enemyId);
            body.SetActive(true);
            actor.SetBody(body);
            actor.SetViewModel(viewModel);
            actor.SetPresenter(presenter);
            actor.SetView(view);
            actor.SetActive(true);
            return presenter;
        }

        /// <inheritdoc/>
        public bool TryGetEnemyViewPort(int enemyId, out IEnemyActorViewPort viewPort) {
            viewPort = _actorManager.TryGetActor(enemyId, out var actor) ? actor.GetPresenter<IEnemyActorViewPort>() : null;
            return viewPort != null;
        }

        /// <inheritdoc/>
        public void Delete(int enemyId) {
            if (!_actorManager.TryGetActor(enemyId, out var actor)) {
                return;
            }

            var assetKey = actor.GetViewModel<EnemyActorViewModel>().AssetKey;
            var body = actor.Body;
            _actorManager.DeleteActor(enemyId);
            body.SetActive(false);
            _availableBodies[assetKey].Push(body);
        }

        /// <inheritdoc/>
        public void DeleteAll() {
            foreach (var enemyId in _actorManager.GetActorIds()) {
                Delete(enemyId);
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            _updateScope.Dispose();
            DeleteAll();
            _actorManager.Dispose();
            foreach (var pool in _availableBodies.Values) {
                foreach (var body in pool) {
                    body.Dispose();
                }
            }

            _availableBodies.Clear();
            _prefabs.Clear();
        }
    }
}
