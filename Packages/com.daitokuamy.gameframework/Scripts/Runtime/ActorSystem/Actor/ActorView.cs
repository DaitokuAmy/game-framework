using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// ActorView基底
    /// </summary>
    public abstract class ActorView : IActorView {
        private readonly Dictionary<Type, ActorViewComponent> _actorComponentDict = new(32);
        private readonly List<ActorViewComponent> _orderedActorComponents = new(32);

        private IDisposable _drawGizmosSubscription;
        private IDisposable _drawGizmosSelectedSubscription;
        private bool _disposed;
        private DisposableScope _activeScope;

        /// <summary>アクティブ状態</summary>
        public virtual bool IsActive => _activeScope != null;
        /// <summary>制御するBody</summary>
        public ActorBody Body { get; private set; }
        /// <summary>Transform情報</summary>
        public Transform Transform => Body.Transform;
        /// <summary>グローバル位置</summary>
        public Vector3 Position {
            get => Body.Position;
            set => Body.Position = value;
        }
        /// <summary>グローバル向き</summary>
        public Quaternion Rotation {
            get => Body.Rotation;
            set => Body.Rotation = value;
        }

        /// <summary>
        /// Componentの取得
        /// </summary>
        public TComponent GetComponent<TComponent>()
            where TComponent : ActorViewComponent {
            if (!_actorComponentDict.TryGetValue(typeof(TComponent), out var component)) {
                return null;
            }

            return (TComponent)component;
        }

        /// <summary>
        /// Componentの追加
        /// </summary>
        /// <param name="component">追加するコンポーネント</param>
        public TComponent AddComponent<TComponent>(TComponent component)
            where TComponent : ActorViewComponent {
            var type = typeof(TComponent);
            if (!_actorComponentDict.TryAdd(type, component)) {
                throw new InvalidOperationException($"Actor component {type} has already been added.");
            }

            component.Initialize();
            _orderedActorComponents.Add(component);
            _orderedActorComponents.Sort((a, b) => a.ExecutionOrder.CompareTo(b.ExecutionOrder));
            return component;
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            ((IActorView)this).Detach();
            DisposeInternal();
            DisposeComponents();
        }

        /// <inheritdoc/>
        void IActorView.Attach(ActorBody body) {
            if (_disposed) {
                throw new ObjectDisposedException(GetType().Name);
            }

            if (Body != null) {
                throw new InvalidOperationException("The view is already attached to an actor body.");
            }

            Body = body ?? throw new ArgumentNullException(nameof(body));
            var gizmoDispatcher = body.GetComponent<GizmoDispatcher>();
            _drawGizmosSubscription = gizmoDispatcher?.DrawGizmosEvent.Subscribe(OnDrawGizmos);
            _drawGizmosSelectedSubscription = gizmoDispatcher?.DrawGizmosSelectedEvent.Subscribe(OnDrawGizmosSelected);
            AttachInternal();
        }

        /// <inheritdoc/>
        void IActorView.Detach() {
            if (Body == null) {
                return;
            }

            ((IActorLifecycle)this).Deactivate();
            DetachInternal();
            _drawGizmosSubscription?.Dispose();
            _drawGizmosSelectedSubscription?.Dispose();
            _drawGizmosSubscription = null;
            _drawGizmosSelectedSubscription = null;
            Body = null;
        }

        /// <inheritdoc/>
        void IActorView.Tick() {
            if (_disposed || _activeScope == null || !Body.IsActive) {
                return;
            }

            var deltaTime = Body.LayeredTime.DeltaTime;
            for (var i = 0; i < _orderedActorComponents.Count; i++) {
                _orderedActorComponents[i].Tick(deltaTime);
            }

            TickInternal(deltaTime);
        }

        /// <inheritdoc/>
        void IActorView.LateTick() {
            if (_disposed || _activeScope == null || !Body.IsActive) {
                return;
            }

            var deltaTime = Body.LayeredTime.DeltaTime;
            for (var i = 0; i < _orderedActorComponents.Count; i++) {
                _orderedActorComponents[i].LateTick(deltaTime);
            }

            LateTickInternal(deltaTime);
        }

        /// <inheritdoc/>
        void IActorLifecycle.Activate() {
            if (_disposed || Body == null || _activeScope != null) {
                return;
            }

            _activeScope = new DisposableScope();
            ActivateInternal(_activeScope);
        }

        /// <inheritdoc/>
        void IActorLifecycle.Deactivate() {
            if (_activeScope == null) {
                return;
            }

            DeactivateInternal();
            _activeScope.Dispose();
            _activeScope = null;
        }

        /// <summary>
        /// ActorBodyを関連付けた際の処理
        /// </summary>
        protected virtual void AttachInternal() {
        }

        /// <summary>
        /// ActorBodyへの関連付けを解除する直前の処理
        /// </summary>
        protected virtual void DetachInternal() {
        }

        /// <summary>
        /// 廃棄時処理
        /// </summary>
        protected virtual void DisposeInternal() {
        }

        /// <summary>
        /// 更新処理
        /// </summary>
        /// <param name="deltaTime">Bodyの時間スケールを適用した経過時間</param>
        protected virtual void TickInternal(float deltaTime) {
        }

        /// <summary>
        /// 後更新処理
        /// </summary>
        /// <param name="deltaTime">Bodyの時間スケールを適用した経過時間</param>
        protected virtual void LateTickInternal(float deltaTime) {
        }

        /// <summary>
        /// アクティブ時処理
        /// </summary>
        /// <param name="scope">アクティブ期間のスコープ</param>
        protected virtual void ActivateInternal(IScope scope) {
        }

        /// <summary>
        /// 非アクティブ時処理
        /// </summary>
        protected virtual void DeactivateInternal() {
        }

        /// <summary>
        /// 選択中ギズモ描画
        /// </summary>
        protected virtual void DrawGizmosSelectedInternal() {
        }

        /// <summary>
        /// ギズモ描画
        /// </summary>
        protected virtual void DrawGizmosInternal() {
        }

        /// <summary>
        /// Componentの廃棄
        /// </summary>
        private void DisposeComponents() {
            foreach (var component in _orderedActorComponents) {
                component.Dispose();
            }

            _orderedActorComponents.Clear();
        }

        /// <summary>
        /// ギズモ描画通知(選択中)
        /// </summary>
        private void OnDrawGizmosSelected() {
            DrawGizmosSelectedInternal();

            foreach (var component in _orderedActorComponents) {
                component.DrawGizmosSelected();
            }
        }

        /// <summary>
        /// ギズモ描画通知
        /// </summary>
        private void OnDrawGizmos() {
            DrawGizmosInternal();

            foreach (var component in _orderedActorComponents) {
                component.DrawGizmos();
            }
        }
    }
}
