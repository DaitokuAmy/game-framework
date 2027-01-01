using System;
using ActionSequencer;
using GameFramework.CameraSystem;
using Unity.Cinemachine;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 汎用カメラ切り替え用のイベント
    /// </summary>
    public sealed class CameraRangeEvent : RangeSequenceEvent {
        // ブレンド情報
        [Serializable]
        public struct Blend {
            [Tooltip("カスタムブレンドを使うか")]
            public bool active;
            [Tooltip("ブレンドパラメータ")]
            public CinemachineBlendDefinition blendDefinition;
        }

        [Tooltip("遷移に使うカメラ名")]
        public string cameraName = "";
        [Tooltip("入り用のブレンド設定")]
        public Blend toBlend;
        [Tooltip("抜け用のブレンド設定")]
        public Blend fromBlend;
    }

    /// <summary>
    /// CameraRangeEvent用のハンドラ
    /// </summary>
    public sealed class CameraRangeEventHandler : RangeSequenceEventHandler<CameraRangeEvent> {
        private readonly CameraSequenceSwitch _cameraSwitch = new();

        private CinemachineBodyComponent _cameraBody;
        private Func<string, bool> _checkFunc;

        /// <summary>
        /// 初期化
        /// </summary>
        /// <param name="cameraBody">操作対象のCinemachineBodyComponent</param>
        /// <param name="checkFunc">カメラの登録キーを受け取り、切り替えを許可する場合に <c>true</c> を返す関数</param>
        public void Setup(CinemachineBodyComponent cameraBody, Func<string, bool> checkFunc = null) {
            _cameraBody = cameraBody;
            _checkFunc = checkFunc;
        }

        /// <summary>
        /// 開始時処理
        /// </summary>
        protected override void OnEnter(CameraRangeEvent sequenceEvent) {
            if (_checkFunc?.Invoke(sequenceEvent.cameraName) ?? true) {
                var blend = sequenceEvent.toBlend.active ? sequenceEvent.toBlend.blendDefinition : (CinemachineBlendDefinition?)null;
                _cameraSwitch.Enter(_cameraBody, sequenceEvent.cameraName, blend);

            }
        }

        /// <summary>
        /// 終了時処理
        /// </summary>
        protected override void OnExit(CameraRangeEvent sequenceEvent) {
            if (_cameraBody != null) {
                var blend = sequenceEvent.fromBlend.active ? sequenceEvent.fromBlend.blendDefinition : (CinemachineBlendDefinition?)null;
                _cameraSwitch.Exit(_cameraBody, blend);
            }
        }

        /// <summary>
        /// キャンセル処理
        /// </summary>
        protected override void OnCancel(CameraRangeEvent sequenceEvent) => OnExit(sequenceEvent);
    }
}