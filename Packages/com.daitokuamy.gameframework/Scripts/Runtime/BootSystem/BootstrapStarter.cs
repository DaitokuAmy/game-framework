using System;
using GameFramework.NavigationSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameFramework.BootSystem {
    /// <summary>
    /// シーンから開始ノードを指定する
    /// </summary>
    public abstract class BootstrapStarter : MonoBehaviour {
        [SerializeField, Tooltip("Bootに使用するシーン名")]
        private string _bootSceneName = "";

        /// <summary>現在利用されているStarter</summary>
        internal static BootstrapStarter Current { get; private set; }

        /// <summary>開始ノードの ID</summary>
        protected internal abstract int NodeId { get; }

        /// <summary>
        /// 開始ノードをセットアップする
        /// </summary>
        /// <param name="node">セットアップする開始ノード</param>
        protected internal virtual void OnNodeSetup(ScreenNode node) {}

        /// <summary>
        /// 初回起動時のゲーム固有引数を取得する
        /// </summary>
        protected internal virtual object[] GetCustomArguments() => Array.Empty<object>();

        /// <summary>
        /// 生成時処理
        /// </summary>
        protected virtual void AwakeInternal() { }

        /// <summary>
        /// 開始時処理
        /// </summary>
        protected virtual void StartInternal() { }

        /// <summary>
        /// 廃棄時処理
        /// </summary>
        protected virtual void OnDestroyInternal() { }

        /// <summary>
        /// 生成時処理
        /// </summary>
        private void Awake() {
            if (Current != null || BootManager.IsExists) {
                DestroyImmediate(gameObject);
                return;
            }

            Current = this;
            AwakeInternal();
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// 開始処理
        /// </summary>
        private void Start() {
            if (Current != this) {
                return;
            }

            if (string.IsNullOrEmpty(_bootSceneName)) {
                Debug.LogError("Boot scene name is empty.");
                return;
            }

            SceneManager.LoadScene(_bootSceneName);
            StartInternal();
        }

        /// <summary>
        /// 廃棄時処理
        /// </summary>
        private void OnDestroy() {
            if (Current != this) {
                return;
            }

            OnDestroyInternal();
            Current = null;
        }
    }
}
