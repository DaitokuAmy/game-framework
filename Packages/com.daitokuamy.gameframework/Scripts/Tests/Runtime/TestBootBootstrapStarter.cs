using System;
using GameFramework.BootSystem;

namespace GameFramework.Tests {
    /// <summary>
    /// BootSystemTests 用の Starter
    /// </summary>
    public sealed class TestBootBootstrapStarter : BootstrapStarter {
        public object[] Arguments { get; set; } = Array.Empty<object>();
        public int StartInternalCount { get; private set; }

        protected override int NodeId => 1;

        protected override object[] GetCustomArguments() {
            return Arguments;
        }

        protected override void StartInternal() {
            StartInternalCount++;
        }
    }
}
