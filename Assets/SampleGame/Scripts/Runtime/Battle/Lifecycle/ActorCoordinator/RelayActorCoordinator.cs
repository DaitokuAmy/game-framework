using System;
using GameFramework;
using GameFramework.ActorSystem;
using SampleGame.Battle.Application;
using SampleGame.Battle.Presentation;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SampleGame.Battle.Lifecycle {
    /// <summary>
    /// 中継機 Actor の生成、更新、解放を管理する
    /// </summary>
    public sealed class RelayActorCoordinator : IRelayActorCoordinator, IDisposable {
        private readonly ActorManager<string> _actorManager = new();
        private readonly DisposableScope _updateScope = new();
        private readonly BattleRelayDisplayGimmick _prefab;
        private readonly Scene _sessionScene;

        /// <summary>
        /// 中継機の Prefab と配置・更新に必要な参照を受け取る
        /// </summary>
        /// <param name="prefab">中継機の生成元</param>
        /// <param name="scheduler">セッションの更新スケジューラー</param>
        /// <param name="sessionScene">中継機の配置先</param>
        public RelayActorCoordinator(BattleRelayDisplayGimmick prefab, UpdateScheduler scheduler, Scene sessionScene) {
            _prefab = prefab;
            _sessionScene = sessionScene;
            scheduler.RegisterUpdate(UpdateOrder.Body, _actorManager.TickBody).RegisterTo(_updateScope);
            scheduler.RegisterLateUpdate(LateUpdateOrder.Body, _actorManager.LateTickBody).RegisterTo(_updateScope);
        }

        /// <inheritdoc/>
        public void Create(string relayId, Vector3 position) {
            var actor = _actorManager.CreateActor(relayId);
            BattleRelayDisplayGimmick instance = null;
            ActorBody body = null;
            try {
                instance = Object.Instantiate(_prefab, position, Quaternion.identity);
                SceneManager.MoveGameObjectToScene(instance.gameObject, _sessionScene);
                body = new ActorBody(instance.gameObject);
                instance.gameObject.SetActive(false);
                var view = new BattleRelayActorView();
                var viewModel = new RelayActorViewModel();
                actor.SetBody(body);
                actor.SetViewModel(viewModel);
                actor.SetPresenter(new RelayActorPresenter(view, viewModel));
                actor.SetView(view);
            }
            catch {
                _actorManager.DeleteActor(relayId);
                if (body != null) {
                    body.Dispose();
                }
                else if (instance != null) {
                    Object.Destroy(instance.gameObject);
                }

                throw;
            }
        }

        /// <inheritdoc/>
        public void SetActive(string relayId, bool active) {
            if (!_actorManager.TryGetActor(relayId, out var actor) || actor.IsActive == active) {
                return;
            }

            var gameObject = actor.Body.GameObject;
            if (active) {
                if (gameObject != null) {
                    gameObject.SetActive(true);
                    actor.SetActive(true);
                }

                return;
            }

            actor.SetActive(false);
            if (gameObject != null) {
                gameObject.SetActive(false);
            }
        }

        /// <inheritdoc/>
        public bool TryGetRelayViewPort(string relayId, out IRelayActorViewPort viewPort) {
            viewPort = _actorManager.TryGetActor(relayId, out var actor) ? actor.GetPresenter<IRelayActorViewPort>() : null;
            return viewPort != null;
        }

        /// <inheritdoc/>
        public void Delete(string relayId) {
            if (_actorManager.TryGetActor(relayId, out var actor)) {
                var body = actor.Body;
                _actorManager.DeleteActor(relayId);
                body?.Dispose();
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            _updateScope.Dispose();
            foreach (var relayId in _actorManager.GetActorIds()) {
                Delete(relayId);
            }

            _actorManager.Dispose();
        }
    }
}
