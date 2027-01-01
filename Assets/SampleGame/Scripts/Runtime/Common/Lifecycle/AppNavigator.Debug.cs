using System.Linq;
using Cysharp.Threading.Tasks;
using SampleGame.Battle.Application;
using SampleGame.Battle.Lifecycle;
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
        private DebugMenu.ItemHandle _restraintDebugMenuItem;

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

            _restraintDebugMenuItem = DebugMenu.AddWindowItem("Battle/Player Restraint", _ => {
                var battle = _engine.GetNodeInParent<BattleSessionNode>();
                if (battle == null || _engine.IsTransitioning || Time.timeScale == 0.0f) {
                    return;
                }

                var player = battle.Resolver.Resolve<PlayerUseCase>();
                if (DebugMenuUtil.ButtonField("拘束", "開始")) {
                    player.TryStartRestraint();
                }
                if (DebugMenuUtil.ButtonField("拘束", "解除")) {
                    player.ReleaseRestraintAsync().Forget();
                }
            });
        }

        /// <summary>
        /// デバッグ機能の解放
        /// </summary>
        private void CleanupDebug() {
            _restraintDebugMenuItem.Dispose();
            _uiDebugMenuItem.Dispose();
            _configDebugMenuItem.Dispose();
            _uiDebugMenuItem = default;
            _restraintDebugMenuItem = default;
            _configDebugMenuItem = default;
        }
    }
}
