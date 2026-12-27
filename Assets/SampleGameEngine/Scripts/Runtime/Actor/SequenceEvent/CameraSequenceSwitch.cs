using System.Collections.Generic;
using System.Runtime.CompilerServices;
using GameFramework;
using GameFramework.CameraSystem;
using Unity.Cinemachine;

namespace SampleGameEngine {
    /// <summary>
    /// 同じ出力で重なったシーケンスイベントの切り替えと復帰を扱う
    /// </summary>
    internal sealed class CameraSequenceSwitch {
        /// <summary>
        /// 同じ出力を共有するシーケンスイベントの要求と復帰先
        /// </summary>
        private sealed class State {
            /// <summary>開始順に並ぶ有効な切り替え要求</summary>
            public List<CameraSequenceSwitch> Requests { get; } = new();
            /// <summary>最初のイベントが開始する直前のカメラキー</summary>
            public string ReturnKey { get; set; }
        }

        private static ConditionalWeakTable<CinemachineBodyComponent, State> s_states = new();

        private string _key;
        private CinemachineBlendDefinition? _enterBlend;

        /// <summary>
        /// イベントのカメラを表示し、終了時の復帰先を記録する
        /// </summary>
        /// <param name="cameraBody">切り替え対象のカメラを管理するBodyコンポーネント</param>
        /// <param name="key">イベント中に使用するカメラの登録キー</param>
        /// <param name="blend">開始時のブレンド。<c>null</c> の場合はBrainの設定を使用</param>
        /// <returns>切り替え要求が登録済み、または新たに登録できた場合は <c>true</c></returns>
        public bool Enter(CinemachineBodyComponent cameraBody, string key, CinemachineBlendDefinition? blend) {
            if (cameraBody == null) {
                return false;
            }

            var state = s_states.GetValue(cameraBody, static _ => new State());
            if (state.Requests.Contains(this)) {
                return true;
            }

            var previous = cameraBody.RequestedCameraKey;
            if (!cameraBody.TrySwitchTo(key, blend)) {
                return false;
            }

            if (state.Requests.Count == 0) {
                state.ReturnKey = previous;
            }

            _key = key;
            _enterBlend = blend;
            state.Requests.Add(this);
            DomainReloadHook.Register(static () => s_states = new());
            return true;
        }

        /// <summary>
        /// イベントの要求を解除し、表示中なら直前の要求に戻る
        /// </summary>
        /// <param name="cameraBody">開始時に使用したBodyコンポーネント</param>
        /// <param name="blend">復帰時のブレンド。<c>null</c> の場合は復帰先の指定かBrainの設定を使用</param>
        public void Exit(CinemachineBodyComponent cameraBody, CinemachineBlendDefinition? blend) {
            if (cameraBody == null || !s_states.TryGetValue(cameraBody, out var state)) {
                return;
            }

            var requests = state.Requests;
            var index = requests.IndexOf(this);
            if (index < 0) {
                return;
            }

            var wasCurrent = index == requests.Count - 1 && cameraBody.RequestedCameraKey == _key;
            requests.RemoveAt(index);
            if (wasCurrent) {
                var next = requests.Count == 0 ? null : requests[^1];
                cameraBody.TrySwitchTo(next?._key ?? state.ReturnKey, blend ?? next?._enterBlend);
            }

            if (requests.Count == 0) {
                s_states.Remove(cameraBody);
            }
        }
    }
}
