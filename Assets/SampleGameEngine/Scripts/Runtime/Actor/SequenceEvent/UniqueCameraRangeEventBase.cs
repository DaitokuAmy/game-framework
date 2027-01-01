using System;
using ActionSequencer;
using GameFramework.CameraSystem;
using Unity.Cinemachine;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// ユニークカメラ切り替え用のイベント
    /// </summary>
    public abstract class UniqueCameraRangeEventBase : RangeSequenceEvent {
        // ブレンド情報
        [Serializable]
        public struct Blend {
            [Tooltip("カスタムブレンドを使うか")]
            public bool active;
            [Tooltip("ブレンドパラメータ")]
            public CinemachineBlendDefinition blendDefinition;
        }
        
        [Tooltip("入り用のブレンド設定")]
        public Blend toBlend;
        [Tooltip("抜け用のブレンド設定")]
        public Blend fromBlend;
    }

    /// <summary>
    /// UniqueCameraRangeEventBase用のハンドラ
    /// </summary>
    public abstract class UniqueCameraRangeEventHandlerBase<TEvent> : RangeSequenceEventHandler<TEvent>
        where TEvent : UniqueCameraRangeEventBase {
        /// <summary>カットブレンド</summary>
        private static readonly CinemachineBlendDefinition CutBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0); 
        
        private readonly CameraSequenceSwitch _cameraSwitch = new();

        private CinemachineBodyComponent _cameraBody;
        private bool _activeCamera;

        /// <summary>制御に使うCinemachineBodyComponent</summary>
        public CinemachineBodyComponent CameraBody => _cameraBody;
        /// <summary>カメラをアクティブにしているか</summary>
        public bool ActiveCamera => _activeCamera;

        /// <summary>
        /// 初期化
        /// </summary>
        /// <param name="cameraBody">操作対象のCinemachineBodyComponent</param>
        protected void SetupInternal(CinemachineBodyComponent cameraBody) {
            _cameraBody = cameraBody;
        }

        /// <summary>
        /// 開始時処理
        /// </summary>
        protected override void OnEnter(TEvent sequenceEvent) {
            if (CheckActive(sequenceEvent)) {
                ActivateCamera(sequenceEvent);
            }
        }

        /// <summary>
        /// 更新処理
        /// </summary>
        protected override void OnUpdate(TEvent sequenceEvent, float elapsedTime) {
            if (CheckActive(sequenceEvent)) {
                ActivateCamera(sequenceEvent, true);
            }
            else {
                DeactivateCamera(sequenceEvent, true);
            }
        }

        /// <summary>
        /// 終了時処理
        /// </summary>
        protected override void OnExit(TEvent sequenceEvent) {
            DeactivateCamera(sequenceEvent);
        }

        /// <summary>
        /// キャンセル処理
        /// </summary>
        protected override void OnCancel(TEvent sequenceEvent) => OnExit(sequenceEvent);

        /// <summary>
        /// カメラ名の取得
        /// </summary>
        /// <param name="sequenceEvent">切り替えを要求するシーケンスイベント</param>
        /// <returns>使用するカメラの登録キー</returns>
        protected abstract string GetCameraName(TEvent sequenceEvent);

        /// <summary>
        /// アクティブ状態かチェック
        /// </summary>
        protected abstract bool CheckActive(TEvent sequenceEvent);

        /// <summary>
        /// アクティブ化された時の処理
        /// </summary>
        protected virtual void OnActivated(TEvent sequenceEvent) {}
        
        /// <summary>
        /// 非アクティブ化された時の処理
        /// </summary>
        protected virtual void OnDeactivated(TEvent sequenceEvent) {}

        /// <summary>
        /// カメラのアクティブ化
        /// </summary>
        /// <param name="sequenceEvent">切り替え元のシーケンスイベント</param>
        /// <param name="forceCut">イベントのブレンド指定に関係なくカットする場合は <c>true</c></param>
        private void ActivateCamera(TEvent sequenceEvent, bool forceCut = false) {
            if (_activeCamera) {
                return;
            }

            var cameraName = GetCameraName(sequenceEvent);
            var blend = forceCut ? CutBlend : sequenceEvent.toBlend.active ? sequenceEvent.toBlend.blendDefinition : (CinemachineBlendDefinition?)null;
            if (!_cameraSwitch.Enter(_cameraBody, cameraName, blend)) {
                return;
            }

            _activeCamera = true;

            OnActivated(sequenceEvent);
        }

        /// <summary>
        /// カメラの非アクティブ化
        /// </summary>
        /// <param name="sequenceEvent">解除する切り替えを要求したシーケンスイベント</param>
        /// <param name="forceCut">イベントのブレンド指定に関係なくカットする場合は <c>true</c></param>
        private void DeactivateCamera(TEvent sequenceEvent, bool forceCut = false) {
            if (!_activeCamera) {
                return;
            }

            var blend = forceCut ? CutBlend : sequenceEvent.fromBlend.active ? sequenceEvent.fromBlend.blendDefinition : (CinemachineBlendDefinition?)null;
            _cameraSwitch.Exit(_cameraBody, blend);
            _activeCamera = false;
            
            OnDeactivated(sequenceEvent);
        }
    }
}