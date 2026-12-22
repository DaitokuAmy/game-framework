#if USE_ACTION_SEQUENCER
using ActionSequencer;
using UnityEngine;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// SequenceController提供用のMonoBehaviour
    /// </summary>
    public sealed class SequenceControllerProvider : MonoBehaviour, ISequencePlayerProvider {
        /// <summary>再生に使用しているController</summary>
        public SequencePlayer SequenceController { get; private set; }

        IReadOnlySequencePlayer ISequencePlayerProvider.SequencePlayer => SequenceController;

        /// <summary>
        /// SequenceControllerの設定
        /// </summary>
        public static void SetController(GameObject gameObject, SequencePlayer sequenceController) {
            var provider = gameObject.GetComponent<SequenceControllerProvider>();
            if (provider == null) {
                provider = gameObject.AddComponent<SequenceControllerProvider>();
            }

            provider.SetControllerInternal(sequenceController);
        }

        /// <summary>
        /// SequenceControllerの設定
        /// </summary>
        private void SetControllerInternal(SequencePlayer controller) {
            SequenceController = controller;
        }
    }
}
#endif
