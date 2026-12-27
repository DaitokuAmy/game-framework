using System.Linq;
using SampleGame.Main.Lifecycle;
using UnityDebugMenu;
using UnityEngine;
using VContainer;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// AppNavigator のデバッグメニュー
    /// </summary>
    partial class AppNavigator {
        private DebugMenu.ItemHandle _configDebugMenuItem;
        private DebugMenu.ItemHandle _uiDebugMenuItem;

        /// <summary>
        /// デバッグ機能の初期化
        /// </summary>
        private void SetupDebug() {
            CleanupDebug();
            _configDebugMenuItem = DebugMenu.AddWindowItem("Common/Config", _ => {
                var qualityLabels = Enumerable.Range(0, QualitySettings.count).Select(x => QualitySettings.names[x]).ToArray();
                using (var changeCheckScope = new DebugMenuUtil.ChangeCheckScope()) {
                    var index = DebugMenuUtil.ArrowOrderField("Quality", QualitySettings.GetQualityLevel(), qualityLabels);
                    if (changeCheckScope.Changed) {
                        QualitySettings.SetQualityLevel(index);
                    }
                }
            });

            _uiDebugMenuItem = DebugMenu.AddWindowItem("Common/UI", _ => {
                if (DebugMenuUtil.ButtonField("Canvas Toggle", "実行")) {
                    var resolver = _engine.GetNodeInParent<MainSessionNode>()?.Resolver;
                    if (resolver == null) {
                        return;
                    }

                    var canvas = resolver.Resolve<UIScreenRoot>().Canvas.gameObject;
                    canvas.SetActive(!canvas.activeSelf);
                }
            });
        }

        /// <summary>
        /// デバッグ機能の解放
        /// </summary>
        private void CleanupDebug() {
            _uiDebugMenuItem.Dispose();
            _configDebugMenuItem.Dispose();
            _uiDebugMenuItem = default;
            _configDebugMenuItem = default;
        }
    }
}
