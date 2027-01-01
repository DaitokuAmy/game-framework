using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// ユニークカメラ切り替え用のイベント
    /// </summary>
    public abstract class CustomUniqueCameraRangeEventBase : UniqueCameraRangeEventBase {
        [Space]
        [Tooltip("遷移に使うカメラ名")]
        public string cameraName = "";
    }

    /// <summary>
    /// イベントハンドラ
    /// </summary>
    public abstract class CustomUniqueCameraRangeEventHandlerBase<TEvent> : UniqueCameraRangeEventHandlerBase<TEvent>
        where TEvent : CustomUniqueCameraRangeEventBase {

        /// <inheritdoc/>
        protected override string GetCameraName(TEvent sequenceEvent) => sequenceEvent.cameraName;
    }
}