using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Profiling;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Body制御クラス基底
    /// </summary>
    [MovedFrom(true, "GameFramework.ActorSystem", null, "SerializedBodyComponent")]
    public abstract class SerializedActorBodyComponent : MonoBehaviour, IActorBodyComponent {
        private CustomSampler _tickSampler;
        private CustomSampler _lateTickSampler;
        private DisposableScope _scope;
        private bool _disposed;

        /// <summary>実行優先度</summary>
        public virtual int ExecutionOrder => 0;
        /// <summary>制御対象のBody</summary>
        public ActorBody Body { get; private set; }

        /// <inheritdoc/>
        void IActorBodyComponent.Initialize(ActorBody body) {
            _tickSampler = CustomSampler.Create($"BodyController.{GetType().Name}.Tick()");
            _lateTickSampler = CustomSampler.Create($"BodyController.{GetType().Name}.LateTick()");
            _scope = new DisposableScope();

            Body = body;
            InitializeInternal(_scope);
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            if (_disposed) {
                return;
            }
            
            _disposed = true;
            DisposeInternal();
            _scope.Dispose();
            Body = null;
        }

        /// <summary>
        /// 廃棄時処理
        /// </summary>
        protected virtual void DisposeInternal() {
        }

        /// <summary>
        /// 初期化処理
        /// </summary>
        protected virtual void InitializeInternal(IScope scope) {
        }

        /// <inheritdoc/>
        void IActorBodyComponent.Tick(float deltaTime) {
            _tickSampler.Begin();
            TickInternal(deltaTime);
            _tickSampler.End();
        }

        /// <summary>
        /// 更新処理
        /// </summary>
        /// <param name="deltaTime">変位時間</param>
        protected virtual void TickInternal(float deltaTime) {
        }

        /// <inheritdoc/>
        void IActorBodyComponent.LateTick(float deltaTime) {
            _lateTickSampler.Begin();
            LateTickInternal(deltaTime);
            _lateTickSampler.End();
        }

        /// <summary>
        /// 後更新処理
        /// </summary>
        /// <param name="deltaTime">変位時間</param>
        protected virtual void LateTickInternal(float deltaTime) {
        }
    }
}
