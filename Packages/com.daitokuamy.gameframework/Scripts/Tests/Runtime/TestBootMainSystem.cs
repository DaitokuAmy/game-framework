using System;
using System.Collections;
using GameFramework.BootSystem;
using GameFramework.NavigationSystem;

namespace GameFramework.Tests {
    /// <summary>
    /// BootSystemTests 用の MainSystem
    /// </summary>
    public sealed class TestBootMainSystem : BootstrapBase {
        public bool ThrowOnStart { get; set; }
        public bool ThrowOnReboot { get; set; }
        public object[] StartArguments { get; private set; }
        public object[] RebootArguments { get; private set; }
        public bool IsWarmingForTest => IsWarming;

        protected override IEnumerator StartRoutineInternal(int nodeId, Action<ScreenNode> setupAction, object[] customArguments) {
            StartArguments = customArguments;
            if (ThrowOnStart) {
                throw new InvalidOperationException("start failed");
            }

            yield break;
        }

        protected override IEnumerator RebootRoutineInternal(int nodeId, Action<ScreenNode> setupAction, object[] customArguments) {
            RebootArguments = customArguments;
            if (ThrowOnReboot) {
                throw new InvalidOperationException("reboot failed");
            }

            yield break;
        }
    }
}
