using System;
using System.Collections.Generic;
using GameFramework.Pooling;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// アクター管理用クラス
    /// </summary>
    public sealed class ActorManager<TKey> : IDisposable {
        private readonly List<IActorRuntime<TKey>> _actorRuntimes = new();
        private readonly Dictionary<TKey, Actor<TKey>> _actorMap = new();
        private readonly ObjectPool<Actor<TKey>> _actorPool;

        private bool _disposed;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="poolMaxSize">プールに保持する未使用アクターの上限</param>
        public ActorManager(int poolMaxSize = 10000) {
            _actorPool = new ObjectPool<Actor<TKey>>(() => {
                var actor = new Actor<TKey>();
                return actor;
            }, actionOnRelease: actor => ((IActorRuntime<TKey>)actor).Terminate(), actionOnDestroy: actor => {
                var runtime = (IActorRuntime<TKey>)actor;
                runtime.Dispose();
            }, maxSize: poolMaxSize);
        }

        /// <summary>
        /// 廃棄時処理
        /// </summary>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;

            _actorMap.Clear();
            foreach (var actorRuntime in _actorRuntimes) {
                _actorPool.Release((Actor<TKey>)actorRuntime);
            }

            _actorPool.Dispose();

            _actorRuntimes.Clear();
        }

        /// <summary>
        /// アクターの生成
        /// </summary>
        /// <param name="id">識別子</param>
        public Actor<TKey> CreateActor(TKey id) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(ActorManager<TKey>));
            }

            if (_actorMap.ContainsKey(id)) {
                throw new ArgumentException($"Actor already exists. key={id}");
            }

            var actor = _actorPool.Get();
            var actorRuntime = (IActorRuntime<TKey>)actor;
            actorRuntime.Initialize(id);
            _actorMap.Add(id, actor);
            _actorRuntimes.Add(actor);
            return actor;
        }

        /// <summary>
        /// アクターの削除
        /// </summary>
        /// <param name="id">識別子</param>
        public void DeleteActor(TKey id) {
            if (!_actorMap.Remove(id, out var actor)) {
                return;
            }

            _actorRuntimes.Remove(actor);
            _actorPool.Release(actor);
        }

        /// <summary>
        /// アクターの削除
        /// </summary>
        /// <param name="actor">対象アクター</param>
        public void DeleteActor(Actor<TKey> actor) {
            if (actor == null) {
                return;
            }

            DeleteActor(actor.Id);
        }

        /// <summary>
        /// アクターの取得
        /// </summary>
        /// <param name="id">識別子</param>
        /// <param name="actor">見つかったアクター</param>
        /// <returns>あればtrue, なければfalse</returns>
        public bool TryGetActor(TKey id, out Actor<TKey> actor) {
            return _actorMap.TryGetValue(id, out actor);
        }

        /// <summary>
        /// アクターの存在チェック
        /// </summary>
        /// <param name="id">識別子</param>
        /// <returns>あればtrue, なければfalse</returns>
        public bool ContainsActor(TKey id) {
            return _actorMap.ContainsKey(id);
        }

        /// <summary>
        /// 現在登録されている Actor の識別子一覧を取得する
        /// </summary>
        public TKey[] GetActorIds() {
            var ids = new TKey[_actorMap.Count];
            _actorMap.Keys.CopyTo(ids, 0);
            return ids;
        }

        /// <summary>
        /// 管理中のプレゼンター更新
        /// </summary>
        /// <param name="deltaTime">経過時間</param>
        public void TickPresenter(float deltaTime) {
            if (_disposed) {
                return;
            }

            foreach (var actorRuntime in _actorRuntimes) {
                actorRuntime.TickPresenter(deltaTime);
            }
        }

        /// <summary>
        /// 管理中のビュー更新
        /// </summary>
        public void TickView() {
            if (_disposed) {
                return;
            }

            foreach (var actorRuntime in _actorRuntimes) {
                actorRuntime.TickView();
            }
        }

        /// <summary>
        /// 管理中のActorBodyを更新
        /// </summary>
        public void TickBody() {
            if (_disposed) {
                return;
            }

            foreach (var actorRuntime in _actorRuntimes) {
                actorRuntime.TickBody();
            }
        }

        /// <summary>
        /// 管理中のプレゼンターの後更新
        /// </summary>
        /// <param name="deltaTime">経過時間</param>
        public void LateTickPresenter(float deltaTime) {
            if (_disposed) {
                return;
            }

            foreach (var actorRuntime in _actorRuntimes) {
                actorRuntime.LateTickPresenter(deltaTime);
            }
        }

        /// <summary>
        /// 管理中のビューの後更新
        /// </summary>
        public void LateTickView() {
            if (_disposed) {
                return;
            }

            foreach (var actorRuntime in _actorRuntimes) {
                actorRuntime.LateTickView();
            }
        }

        /// <summary>
        /// 管理中のActorBodyを後更新
        /// </summary>
        public void LateTickBody() {
            if (_disposed) {
                return;
            }

            foreach (var actorRuntime in _actorRuntimes) {
                actorRuntime.LateTickBody();
            }
        }
    }
}
