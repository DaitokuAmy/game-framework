using System;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Viewの有無にかかわらず、Actorの表示状態を保持する基底クラス
    /// </summary>
    public abstract class ActorViewModel : IDisposable {
        /// <inheritdoc/>
        public virtual void Dispose() {
        }
    }
}
