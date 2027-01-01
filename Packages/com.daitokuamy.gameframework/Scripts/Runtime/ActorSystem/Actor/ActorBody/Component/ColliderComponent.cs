using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Body用のCollider制御クラス
    /// </summary>
    [AddComponentMenu("")]
    public sealed class ColliderComponent : SerializedActorBodyComponent {
        // キャッシュ用のMaterial情報リスト
        private readonly Dictionary<string, List<Collider>> _colliderInfos = new();

        private readonly ObservableEvent _refreshedEvent = new();
        private readonly ObservableEvent<Collider> _triggerEnterEvent = new();
        private readonly ObservableEvent<Collider> _triggerStayEvent = new();
        private readonly ObservableEvent<Collider> _triggerExitEvent = new();
        private readonly ObservableEvent<Collision> _collisionEnterEvent = new();
        private readonly ObservableEvent<Collision> _collisionStayEvent = new();
        private readonly ObservableEvent<Collision> _collisionExitEvent = new();
        private readonly ObservableEvent<ControllerColliderHit> _controllerColliderHitEvent = new();

        /// <summary>Collider情報のリフレッシュ</summary>
        public IReadOnlyObservableEvent RefreshedEvent => _refreshedEvent;

        /// <summary>TriggerEnterイベント通知</summary>
        public IReadOnlyObservableEvent<Collider> TriggerEnterEvent => _triggerEnterEvent;
        /// <summary>TriggerStayイベント通知</summary>
        public IReadOnlyObservableEvent<Collider> TriggerStayEvent => _triggerStayEvent;
        /// <summary>TriggerExitイベント通知</summary>
        public IReadOnlyObservableEvent<Collider> TriggerExitEvent => _triggerExitEvent;

        /// <summary>CollisionEnterイベント通知</summary>
        public IReadOnlyObservableEvent<Collision> CollisionEnterEvent => _collisionEnterEvent;
        /// <summary>CollisionStayイベント通知</summary>
        public IReadOnlyObservableEvent<Collision> CollisionStayEvent => _collisionStayEvent;
        /// <summary>CollisionExitイベント通知</summary>
        public IReadOnlyObservableEvent<Collision> CollisionExitEvent => _collisionExitEvent;
        
        /// <summary>ControllerColliderHitイベント通知</summary>
        public IReadOnlyObservableEvent<ControllerColliderHit> ControllerColliderHitEvent => _controllerColliderHitEvent;

        /// <summary>
        /// 制御キーの一覧を取得
        /// </summary>
        public string[] GetKeys() {
            return _colliderInfos.Keys.ToArray();
        }

        /// <summary>
        /// コライダー情報の取得
        /// </summary>
        /// <param name="key">制御用キー</param>
        public IReadOnlyList<Collider> GetColliders(string key) {
            if (_colliderInfos.TryGetValue(key, out var result)) {
                return result;
            }

            return Array.Empty<Collider>();
        }

        /// <summary>
        /// レイヤーの設定
        /// </summary>
        /// <param name="key">制御キー</param>
        /// <param name="layer">設定するレイヤー</param>
        public void SetLayer(string key, int layer) {
            var colliders = GetColliders(key);
            foreach (var collider in colliders) {
                collider.gameObject.layer = layer;
            }
        }

        /// <summary>
        /// レイヤーの設定（管理対象のコライダー全て）
        /// </summary>
        /// <param name="layer">設定するレイヤー</param>
        public void SetLayer(int layer) {
            foreach (var list in _colliderInfos.Values) {
                foreach (var collider in list) {
                    collider.gameObject.layer = layer;
                }
            }
        }

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            Body.ChangedCompositionEvent.Subscribe(CreateColliderInfos).RegisterTo(scope);
            CreateColliderInfos();
        }

        /// <summary>
        /// コライダー情報の生成
        /// </summary>
        private void CreateColliderInfos() {
            _colliderInfos.Clear();

            var partsList = Body.GetComponentsInChildren<ColliderParts>(true);
            for (var i = 0; i < partsList.Length; i++) {
                var parts = partsList[i];
                for (var j = 0; j < parts.infos.Length; j++) {
                    var info = parts.infos[j];

                    if (!_colliderInfos.TryGetValue(info.key, out var list)) {
                        list = new List<Collider>(info.colliders.Where(x => x != null));
                        _colliderInfos.Add(info.key, list);
                    }
                    else {
                        list.AddRange(info.colliders.Where(x => x != null));
                    }
                }
            }

            _refreshedEvent.Invoke();
        }

        /// <summary>
        /// Trigger判定時通知
        /// </summary>
        private void OnTriggerEnter(Collider other) {
            _triggerEnterEvent.Invoke(other);
        }

        private void OnTriggerStay(Collider other) {
            _triggerStayEvent.Invoke(other);
        }

        private void OnTriggerExit(Collider other) {
            _triggerExitEvent.Invoke(other);
        }

        /// <summary>
        /// Collision判定時通知
        /// </summary>
        private void OnCollisionEnter(Collision collision) {
            _collisionEnterEvent.Invoke(collision);
        }

        private void OnCollisionStay(Collision collision) {
            _collisionStayEvent.Invoke(collision);
        }

        private void OnCollisionExit(Collision collision) {
            _collisionExitEvent.Invoke(collision);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit) {
            _controllerColliderHitEvent.Invoke(hit);
        }
    }
}
