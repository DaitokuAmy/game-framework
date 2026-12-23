using System;
using ActionSequencer;
using Unity.Cinemachine;
using GameFramework.CameraSystem;
using GameFramework;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// SplineCamera切り替え再生イベント
    /// </summary>
    public sealed class SplineCameraRangeEvent : RangeSequenceEvent {
        // ブレンド情報
        [Serializable]
        public struct Blend {
            [Tooltip("Blendを上書きするか")]
            public bool active;
            [Tooltip("ブレンド情報")]
            public CinemachineBlendDefinition blendDefinition;
        }

        [Tooltip("切り替えるカメラ名")]
        public string cameraName = "";

        [Header("ブレンド情報")]
        [Tooltip("行き遷移時のBlend")]
        public Blend toBlend;
        [Tooltip("戻り遷移時のBlend")]
        public Blend fromBlend;

        [Header("スプライン情報")]
        [Tooltip("スプライン再生情報")]
        public SplineCameraComponent.Context context;
        [Tooltip("アニメーションの再生開始時間")]
        public float startTime;
        [Tooltip("Rootを追従させるか")]
        public bool constraintRoot;
    }

    /// <summary>
    /// イベントハンドラ
    /// </summary>
    public sealed class SplineCameraRangeEventHandler : RangeSequenceEventHandler<SplineCameraRangeEvent> {
        private readonly CameraSequenceSwitch _cameraSwitch = new();

        private CinemachineBodyComponent _cameraBody;
        private Transform _root;
        private LayeredTime _layeredTime;

        /// <summary>
        /// 初期化処理
        /// </summary>
        /// <param name="cameraBody">カメラの取得と切り替えを行うBodyコンポーネント</param>
        /// <param name="root">カメラ演出の基準となるTransform</param>
        /// <param name="layeredTime">演出の再生に使用する時間。<c>null</c> の場合はカメラの更新時間を使用</param>
        public void Setup(CinemachineBodyComponent cameraBody, Transform root, LayeredTime layeredTime = null) {
            _cameraBody = cameraBody;
            _root = root;
            _layeredTime = layeredTime;
        }

        /// <summary>
        /// 開始時処理
        /// </summary>
        protected override void OnEnter(SplineCameraRangeEvent sequenceEvent) {
            if (_cameraBody != null) {
                if (_cameraBody.TryGetCameraComponent<SplineCameraComponent>(sequenceEvent.cameraName, out var component)) {
                    var parent = _root;
                    var relativePos = Vector3.zero;
                    var relativeRot = Quaternion.identity;
                    if (!sequenceEvent.constraintRoot) {
                        parent = null;
                        if (_root != null) {
                            relativePos = _root.position;
                            relativeRot = _root.rotation;
                        }
                    }

                    component.Setup(sequenceEvent.context, sequenceEvent.startTime, parent, relativePos, relativeRot, _layeredTime);
                }

                var blend = sequenceEvent.toBlend.active ? sequenceEvent.toBlend.blendDefinition : (CinemachineBlendDefinition?)null;
                _cameraSwitch.Enter(_cameraBody, sequenceEvent.cameraName, blend);
            }
        }

        /// <summary>
        /// 終了時処理
        /// </summary>
        protected override void OnExit(SplineCameraRangeEvent sequenceEvent) {
            if (_cameraBody != null) {
                var blend = sequenceEvent.fromBlend.active ? sequenceEvent.fromBlend.blendDefinition : (CinemachineBlendDefinition?)null;
                _cameraSwitch.Exit(_cameraBody, blend);
            }
        }

        /// <summary>
        /// キャンセル時処理
        /// </summary>
        protected override void OnCancel(SplineCameraRangeEvent sequenceEvent) {
            OnExit(sequenceEvent);
        }
    }
}