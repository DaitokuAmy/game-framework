using System.Linq;
using SampleGame.Lifecycle;
using UnityDebugMenu;
using UnityEngine;
using VContainer;

namespace SampleGame.Main.Lifecycle {
    /// <summary>
    /// メインシステム（Debug用処理）
    /// </summary>
    partial class SampleGameBootstrap {
        /// <summary>
        /// デバッグ機能の初期化
        /// </summary>
        private void SetupDebug() {
            DebugMenu.AddWindowItem("Common/Config", _ => {
                var qualityLabels = Enumerable.Range(0, QualitySettings.count).Select(x => QualitySettings.names[x]).ToArray();
                using (var changeCheckScope = new DebugMenuUtil.ChangeCheckScope()) {
                    var index = DebugMenuUtil.ArrowOrderField("Quality", QualitySettings.GetQualityLevel(), qualityLabels);
                    if (changeCheckScope.Changed) {
                        QualitySettings.SetQualityLevel(index);
                    }
                }
            });

            DebugMenu.AddWindowItem("Common/UI", _ => {
                if (DebugMenuUtil.ButtonField("Canvas Toggle", "実行")) {
                    var resolver = Navigation.GetNodeInParent<MainSessionNode>()?.Resolver;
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
            DebugMenu.RemoveItem("Common");
        }
    }
}
