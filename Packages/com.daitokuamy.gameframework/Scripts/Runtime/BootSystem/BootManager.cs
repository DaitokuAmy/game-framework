using System;
using System.Collections;
using GameFramework.NavigationSystem;
using UnityEngine;
using UnityEngine.Serialization;

namespace GameFramework.BootSystem {
    /// <summary>
    /// システムのブートをハンドリングするためのクラス
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class BootManager : MonoBehaviour {
        /// <summary>
        /// 状態
        /// </summary>
        private enum State {
            /// <summary>無効値</summary>
            Invalid = -1,
            /// <summary>初期化中</summary>
            Starting,
            /// <summary>アクティブ</summary>
            Active,
            /// <summary>リブート中</summary>
            Rebooting,
            /// <summary>廃棄済み</summary>
            Destroyed,
        }

        private static BootManager s_instance;

        [SerializeField, Tooltip("起動とリブートを実行するブートストラップ")]
        [FormerlySerializedAs("_mainSystem")]
        private BootstrapBase _bootstrap;

        private State _currentState = State.Invalid;

        /// <summary>存在するか</summary>
        public static bool IsExists => s_instance != null;
        /// <summary>アクティブ状態か</summary>
        public static bool IsActive => (s_instance?._currentState ?? State.Invalid) == State.Active;

        /// <summary>
        /// 開始ノードを指定してリブートする
        /// </summary>
        /// <param name="nodeId">リブート後の開始ノード ID</param>
        /// <param name="setupAction">開始ノードのセットアップ処理</param>
        /// <param name="customArguments">ゲーム固有の準備処理に渡す引数</param>
        public static void Reboot(int nodeId, Action<ScreenNode> setupAction = null, params object[] customArguments) {
            if (s_instance == null) {
                throw new InvalidOperationException("boot manager is not found.");
            }

            s_instance.RebootInternal(nodeId, setupAction, customArguments ?? Array.Empty<object>());
        }

        /// <summary>
        /// リブート処理(内部用)
        /// </summary>
        /// <param name="nodeId">開始ノードの ID</param>
        /// <param name="setupAction">開始ノードのセットアップ処理</param>
        /// <param name="customArguments">ゲーム固有の準備処理に渡す引数</param>
        private void RebootInternal(int nodeId, Action<ScreenNode> setupAction, object[] customArguments) {
            if (_currentState != State.Active) {
                throw new InvalidOperationException($"Invalid boot manager state. {_currentState}");
            }

            // リブート状態にしてコルーチン実行
            StartCoroutine(RebootRoutine(nodeId, setupAction, customArguments));
        }

        /// <summary>
        /// 初期化処理コルーチン
        /// </summary>
        /// <param name="nodeId">開始ノードの ID</param>
        /// <param name="setupAction">開始ノードのセットアップ処理</param>
        /// <param name="customArguments">ゲーム固有の準備処理に渡す引数</param>
        private IEnumerator StartRoutine(int nodeId, Action<ScreenNode> setupAction, object[] customArguments) {
            _currentState = State.Starting;

            try {
                if (_bootstrap != null) {
                    yield return _bootstrap.StartRoutine(nodeId, setupAction, customArguments);
                }
                else {
                    Debug.LogWarning("Bootstrap is null.");
                }
            }
            finally {
                if (s_instance == this) {
                    _currentState = State.Active;
                }
            }
        }

        /// <summary>
        /// リブート処理コルーチン
        /// </summary>
        /// <param name="nodeId">開始ノードの ID</param>
        /// <param name="setupAction">開始ノードのセットアップ処理</param>
        /// <param name="customArguments">ゲーム固有の準備処理に渡す引数</param>
        private IEnumerator RebootRoutine(int nodeId, Action<ScreenNode> setupAction, object[] customArguments) {
            _currentState = State.Rebooting;

            try {
                if (_bootstrap != null) {
                    yield return _bootstrap.RebootRoutine(nodeId, setupAction, customArguments);
                }
                else {
                    Debug.LogWarning("Bootstrap is null.");
                }
            }
            finally {
                if (s_instance == this) {
                    _currentState = State.Active;
                }
            }
        }

        /// <summary>
        /// 生成時処理
        /// </summary>
        private void Awake() {
            if (s_instance != null) {
                DestroyImmediate(this);
                Debug.LogWarning($"Already exists BootManager.");
                return;
            }

            s_instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// 廃棄時処理
        /// </summary>
        private void OnDestroy() {
            if (s_instance != this) {
                return;
            }

            _currentState = State.Destroyed;
            s_instance = null;
        }

        /// <summary>
        /// 開始処理
        /// </summary>
        private IEnumerator Start() {
            if (s_instance != this) {
                yield break;
            }

            var starter = BootstrapStarter.Current;
            var nodeId = starter != null ? starter.NodeId : _bootstrap?.DefaultNodeId ?? NavigationEngine.InvalidNodeId;
            Action<ScreenNode> setupAction = starter != null ? starter.OnNodeSetup : null;
            var customArguments = starter?.GetCustomArguments() ?? Array.Empty<object>();

            yield return StartRoutine(nodeId, setupAction, customArguments);

            // Starterを削除
            if (starter != null) {
                Destroy(starter.gameObject);
            }
        }
    }
}
