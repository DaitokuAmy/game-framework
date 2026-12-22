using NUnit.Framework;

namespace GameFramework.Tests {
    /// <summary>
    /// Common 配下の回帰テスト
    /// </summary>
    public sealed class CommonRegressionTests {
        /// <summary>
        /// 追加時キャンセルで待機中の低優先度コマンドが破棄されることを検証
        /// </summary>
        [Test]
        public void CommandManager_AddingHighPriorityCanceler_DestroysLowerPriorityStandbyCommands() {
            using var manager = new CommandManager();

            var lowPriorityCommand = new TestCommand(priority: 1);
            var cancelerCommand = new TestCommand(priority: 10, addedCancelLowPriorityOthers: true);

            manager.Add(lowPriorityCommand);
            manager.Add(cancelerCommand);

            Assert.That(lowPriorityCommand.CurrentState, Is.EqualTo(CommandState.Destroyed));
            Assert.That(cancelerCommand.CurrentState, Is.EqualTo(CommandState.Standby));
        }

        /// <summary>
        /// 実行時キャンセルで実行中の低優先度コマンドが破棄されることを検証
        /// </summary>
        [Test]
        public void CommandManager_ExecutingHighPriorityCanceler_DestroysLowerPriorityExecutingCommands() {
            using var manager = new CommandManager();

            var lowPriorityCommand = new TestCommand(priority: 1, keepRunning: true);
            var cancelerCommand = new TestCommand(priority: 10, executedCancelLowPriorityOthers: true, keepRunning: true);

            manager.Add(lowPriorityCommand);
            manager.Update();
            manager.Add(cancelerCommand);
            manager.Update();

            Assert.That(lowPriorityCommand.CurrentState, Is.EqualTo(CommandState.Destroyed));
            Assert.That(cancelerCommand.CurrentState, Is.EqualTo(CommandState.Executing));
        }

        /// <summary>
        /// 後更新と固定更新を解除後に再登録できることを検証する
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        /// <param name="fixedUpdate">固定更新を対象にするか</param>
        public void UpdateScheduler_CanReregisterAfterDisposal(bool fixedUpdate) {
            using var scheduler = new UpdateScheduler();
            var callCount = 0;
            System.Action callback = () => callCount++;
            System.Func<int, System.Action, System.IDisposable> register = fixedUpdate
                ? scheduler.RegisterFixedUpdate
                : scheduler.RegisterLateUpdate;
            System.Action tick = fixedUpdate ? scheduler.FixedUpdate : scheduler.LateUpdate;

            using var first = register(0, callback);
            tick();
            first.Dispose();
            tick();
            Assert.That(callCount, Is.EqualTo(1));

            using var second = register(0, callback);
            tick();
            Assert.That(callCount, Is.EqualTo(2));
        }

        /// <summary>
        /// 登録順、実行中の解除、次回更新への登録を検証する
        /// </summary>
        [Test]
        public void UpdateScheduler_ChangesDuringUpdateRespectExecutionOrder() {
            using var scheduler = new UpdateScheduler();
            var calls = new System.Collections.Generic.List<int>();
            using var canceled = scheduler.RegisterUpdate(20, () => calls.Add(99));
            using var sameOrder = scheduler.RegisterUpdate(10, () => calls.Add(10));
            using var first = scheduler.RegisterUpdate(0, () => {
                calls.Add(0);
                canceled.Dispose();
                scheduler.RegisterUpdate(5, () => calls.Add(5));
            });
            using var last = scheduler.RegisterUpdate(10, () => calls.Add(11));

            scheduler.Update();
            Assert.That(calls, Is.EqualTo(new[] { 0, 10, 11 }));

            first.Dispose();
            calls.Clear();
            scheduler.Update();
            Assert.That(calls, Is.EqualTo(new[] { 5, 10, 11 }));
        }

        /// <summary>
        /// テスト用コマンド
        /// </summary>
        private sealed class TestCommand : Command {
            private readonly bool _keepRunning;

            public override int Priority { get; }
            public override bool AddedCancelLowPriorityOthers { get; }
            public override bool ExecutedCancelLowPriorityOthers { get; }

            public TestCommand(int priority, bool addedCancelLowPriorityOthers = false, bool executedCancelLowPriorityOthers = false, bool keepRunning = false) {
                Priority = priority;
                AddedCancelLowPriorityOthers = addedCancelLowPriorityOthers;
                ExecutedCancelLowPriorityOthers = executedCancelLowPriorityOthers;
                _keepRunning = keepRunning;
            }

            protected override bool UpdateInternal() {
                return _keepRunning;
            }
        }
    }
}