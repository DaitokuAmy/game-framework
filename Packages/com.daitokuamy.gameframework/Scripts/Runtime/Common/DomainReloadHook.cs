using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace GameFramework {
    /// <summary>
    /// Play Mode の切り替えやアセンブリの再読み込みに合わせて静的状態をリセットする
    /// </summary>
    public static class DomainReloadHook {
        private static readonly HashSet<Action> ResetActions = new();

        /// <summary>
        /// 次回のリセットで実行する処理を登録する
        /// </summary>
        /// <param name="resetAction">静的状態をリセットする処理</param>
        public static void Register(Action resetAction) {
            if (resetAction == null) {
                throw new ArgumentNullException(nameof(resetAction));
            }

            ResetActions.Add(resetAction);
        }
        /// <summary>
        /// リセット処理の登録を解除する
        /// </summary>
        /// <param name="resetAction">登録を解除する処理</param>
        public static void Unregister(Action resetAction) {
            ResetActions.Remove(resetAction);
        }
        /// <summary>
        /// 登録されているリセット処理をすべて解除する
        /// </summary>
        public static void Clear() => ResetActions.Clear();

        /// <summary>
        /// 登録を消費し、各リセット処理を実行する
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll() {
            if (ResetActions.Count == 0) {
                return;
            }

            var resetActions = new Action[ResetActions.Count];
            ResetActions.CopyTo(resetActions);
            ResetActions.Clear();

            foreach (var resetAction in resetActions) {
                try {
                    resetAction();
                }
                catch (Exception exception) {
                    Debug.LogException(exception);
                }
            }
        }
#if UNITY_EDITOR
        /// <summary>
        /// Editor の切り替えとアセンブリ再読み込みを購読する
        /// </summary>
        [InitializeOnLoadMethod]
        private static void InstallEditorHooks() {
            AssemblyReloadEvents.beforeAssemblyReload -= ResetAll;
            AssemblyReloadEvents.beforeAssemblyReload += ResetAll;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }
        /// <summary>
        /// Play Mode の開始前と Edit Mode に戻ったときに状態をリセットする
        /// </summary>
        /// <param name="state">Editor の Play Mode の遷移状態</param>
        private static void OnPlayModeStateChanged(PlayModeStateChange state) {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredEditMode) {
                ResetAll();
            }
        }
#endif
    }
}
