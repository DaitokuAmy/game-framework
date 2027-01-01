using UnityEngine;
#if USE_R3
using System.Threading;
using R3;
#endif

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Body用のRx拡張メソッド
    /// </summary>
    public static class ActorBodyObservables {
#if USE_R3
        /// <summary>
        /// TriggerEnter監視
        /// </summary>
        public static Observable<Collider> TriggerEnterAsObservable(this ColliderComponent source, CancellationToken ct = default) {
            return AsObservable(source.TriggerEnterEvent, ct);
        }

        /// <summary>
        /// TriggerStay監視
        /// </summary>
        public static Observable<Collider> TriggerStayAsObservable(this ColliderComponent source, CancellationToken ct = default) {
            return AsObservable(source.TriggerStayEvent, ct);
        }

        /// <summary>
        /// TriggerExit監視
        /// </summary>
        public static Observable<Collider> TriggerExitAsObservable(this ColliderComponent source, CancellationToken ct = default) {
            return AsObservable(source.TriggerExitEvent, ct);
        }

        /// <summary>
        /// CollisionEnter監視
        /// </summary>
        public static Observable<Collision> CollisionEnterAsObservable(this ColliderComponent source, CancellationToken ct = default) {
            return AsObservable(source.CollisionEnterEvent, ct);
        }

        /// <summary>
        /// CollisionStay監視
        /// </summary>
        public static Observable<Collision> CollisionStayAsObservable(this ColliderComponent source, CancellationToken ct = default) {
            return AsObservable(source.CollisionStayEvent, ct);
        }

        /// <summary>
        /// CollisionExit監視
        /// </summary>
        public static Observable<Collision> CollisionExitAsObservable(this ColliderComponent source, CancellationToken ct = default) {
            return AsObservable(source.CollisionExitEvent, ct);
        }

        /// <summary>
        /// ControllerColliderHit監視
        /// </summary>
        public static Observable<ControllerColliderHit> ControllerColliderHitAsObservable(this ColliderComponent source, CancellationToken ct = default) {
            return AsObservable(source.ControllerColliderHitEvent, ct);
        }

        /// <summary>
        /// 読み取り専用イベントをR3のストリームに変換
        /// </summary>
        /// <param name="source">購読するイベント</param>
        /// <param name="ct">購読の終了を通知するトークン</param>
        private static Observable<T> AsObservable<T>(IReadOnlyObservableEvent<T> source, CancellationToken ct) {
            return Observable.Create<T>(observer => source.Subscribe(observer.OnNext)).TakeUntil(ct);
        }
#endif
    }
}
