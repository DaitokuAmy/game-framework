using GameFramework.ActorSystem;
using GameFramework.CameraSystem;
using UnityEngine;

namespace Sample.Presentation {
    /// <summary>
    /// カメラ制御用アクタービュー
    /// </summary>
    public class CameraActorView : ActorView {
        private readonly Transform _targetPoint;

        /// <summary>このViewが使用するCinemachineのBodyコンポーネント</summary>
        public CinemachineBodyComponent CameraBody => Body.GetBodyComponent<CinemachineBodyComponent>();

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="body">制御するカメラのBody</param>
        public CameraActorView(Body body)
            : base(body) {
            _targetPoint = Body.Locators["TargetPoint"];
        }

        /// <summary>
        /// ターゲットのTransform情報を設定
        /// </summary>
        /// <param name="position">ターゲットのワールド座標</param>
        /// <param name="rotation">ターゲットのワールド回転</param>
        public void SetTargetTransform(Vector3 position, Quaternion rotation) {
            _targetPoint.position = position;
            _targetPoint.rotation = rotation;
        }
    }
}
