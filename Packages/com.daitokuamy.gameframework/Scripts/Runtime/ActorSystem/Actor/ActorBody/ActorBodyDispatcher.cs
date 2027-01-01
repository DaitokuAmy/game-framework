using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// Bodyの生成と同時に付与されるMonoBehaviour
    /// </summary>
    [MovedFrom(true, "GameFramework.ActorSystem", null, "BodyDispatcher")]
    public sealed class ActorBodyDispatcher : MonoBehaviour {
        /// <summary>対象のBody</summary>
        public ActorBody Body { get; private set; }

        /// <summary>
        /// 生成時処理
        /// </summary>
        public void Initialize(ActorBody body) {
            Body = body;
        }

        /// <summary>
        /// 廃棄時処理
        /// </summary>
        private void OnDestroy() {
            if (Body != null) {
                Body.Dispose();
                Body = null;
            }
        }
    }
}
