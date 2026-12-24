using ActionSequencer;
using GameFramework.ActorSystem;
using GameFramework.CameraSystem;
using GameFramework.VfxSystem;

namespace SampleGameEngine {
    /// <summary>
    /// SequenceController用の拡張メソッド定義クラス
    /// </summary>
    public static class SequenceControllerExtensions {
        /// <summary>
        /// Body用カメライベントのバインド
        /// </summary>
        /// <param name="source">イベントをバインドするシーケンスプレイヤー</param>
        /// <param name="body">カメラの基準姿勢と再生時間を提供するBody</param>
        /// <param name="cameraBody">カメラの取得と切り替えを行うBodyコンポーネント</param>
        public static void BindBodyCameraEvent(this IReadOnlySequencePlayer source, ActorBody body, CinemachineBodyComponent cameraBody) {
            source.BindRangeEventHandler<CameraRangeEvent, CameraRangeEventHandler>(handler => { handler.Setup(cameraBody); });
            source.BindRangeEventHandler<MotionCameraRangeEvent, MotionCameraRangeEventHandler>(
                handler => { handler.Setup(cameraBody, body.Transform, body.LayeredTime); });
            source.BindRangeEventHandler<LookAtMotionCameraRangeEvent, LookAtMotionCameraRangeEventHandler>(handler => { handler.Setup(cameraBody, body.Transform, body.LayeredTime); });
            source.BindRangeEventHandler<SplineCameraRangeEvent, SplineCameraRangeEventHandler>(
                handler => { handler.Setup(cameraBody, body.Transform, body.LayeredTime); });
        }

        /// <summary>
        /// Body用エフェクトイベントのバインド
        /// </summary>
        public static void BindBodyEffectEvent(this IReadOnlySequencePlayer self, ActorBody body, VfxManager vfxManager) {
            self.BindRangeEventHandler<BodyEffectRangeEvent, BodyEffectRangeEventHandler>(handler => handler.Setup(vfxManager, body));
            self.BindSignalEventHandler<BodyEffectSignalEvent, BodyEffectSignalEventHandler>(handler => handler.Setup(vfxManager, body));
        }

        /// <summary>
        /// Body用ギミックイベントのバインド
        /// </summary>
        public static void BindBodyGimmickEvent(this IReadOnlySequencePlayer self, ActorBody body) {
            var gimmickComponent = body.GetBodyComponent<GimmickComponent>();
            if (gimmickComponent == null) {
                return;
            }

            self.BindSignalEventHandler<BodyActiveGimmickSingleEvent, BodyActiveGimmickSingleEventHandler>(handler => handler.Setup(gimmickComponent));
            self.BindSignalEventHandler<BodyAnimationGimmickSingleEvent, BodyAnimationGimmickSingleEventHandler>(handler => handler.Setup(gimmickComponent));
            self.BindSignalEventHandler<BodyInvokeGimmickSingleEvent, BodyInvokeGimmickSingleEventHandler>(handler => handler.Setup(gimmickComponent));
            self.BindSignalEventHandler<BodyFloatChangeGimmickSingleEvent, BodyFloatChangeGimmickSingleEventHandler>(handler => handler.Setup(gimmickComponent));
            self.BindSignalEventHandler<BodyVectorChangeGimmickSingleEvent, BodyVectorChangeGimmickSingleEventHandler>(handler => handler.Setup(gimmickComponent));
            self.BindSignalEventHandler<BodyColorChangeGimmickSingleEvent, BodyColorChangeGimmickSingleEventHandler>(handler => handler.Setup(gimmickComponent));
            self.BindSignalEventHandler<BodyHdrColorChangeGimmickSingleEvent, BodyHdrColorChangeGimmickSingleEventHandler>(handler => handler.Setup(gimmickComponent));
            self.BindSignalEventHandler<BodyStateGimmickSingleEvent, BodyStateGimmickSingleEventHandler>(handler => handler.Setup(gimmickComponent));

            self.BindRangeEventHandler<BodyActiveGimmickRangeEvent, BodyActiveGimmickRangeEventHandler>(handler => handler.Setup(gimmickComponent));
            self.BindRangeEventHandler<BodyAnimationGimmickRangeEvent, BodyAnimationGimmickRangeEventHandler>(handler => handler.Setup(gimmickComponent));
            self.BindRangeEventHandler<BodyStateGimmickRangeEvent, BodyStateGimmickRangeEventHandler>(handler => handler.Setup(gimmickComponent));
        }
    }
}