using System;
using System.Collections;
using System.Threading;
using GameFramework.NavigationSystem;
using NUnit.Framework;

#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.Tests {
    /// <summary>
    /// NavigationSystemの回帰テスト
    /// </summary>
    public class NavigationSystemTests {
        private const int RootNodeId = 1;
        private const int SessionNodeId = 2;
        private const int ScreenNodeId = 3;
        private const int LeftSessionNodeId = 4;
        private const int LeftScreenNodeId = 5;
        private const int RightSessionNodeId = 6;
        private const int RightScreenNodeId = 7;

        /// <summary>
        /// テスト用RootNode
        /// </summary>
        public sealed class TestRootNode : SessionNode {
        }

        /// <summary>
        /// テスト用SessionNode
        /// </summary>
        public sealed class TestSessionNode : SessionNode {
        }

        /// <summary>
        /// テスト用ScreenNode
        /// </summary>
        public sealed class TestScreenNode : ScreenNode {
        }

        /// <summary>
        /// Load / Initialize / Release を計測する最上位 Session
        /// </summary>
        public sealed class LifecycleTrackingRootNode : SessionNode {
            public static int StandbyCount { get; private set; }
            public static int LoadCount { get; private set; }
            public static int InitializeCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public static void ResetState() {
                StandbyCount = 0;
                LoadCount = 0;
                InitializeCount = 0;
                ReleaseCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }

            protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                LoadCount++;
                yield break;
            }

            protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                InitializeCount++;
                yield break;
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// Load / Initialize / Release を計測する SessionNode
        /// </summary>
        public sealed class LifecycleTrackingSessionNode : SessionNode {
            public static int StandbyCount { get; private set; }
            public static int LoadCount { get; private set; }
            public static int InitializeCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public static void ResetState() {
                StandbyCount = 0;
                LoadCount = 0;
                InitializeCount = 0;
                ReleaseCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }

            protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                LoadCount++;
                yield break;
            }

            protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                InitializeCount++;
                yield break;
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// Load / Initialize / Activate / Release を計測する ScreenNode
        /// </summary>
        public sealed class LifecycleTrackingScreenNode : ScreenNode {
            public static LifecycleTrackingScreenNode Current { get; private set; }

            public static int StandbyCount { get; private set; }
            public static int LoadCount { get; private set; }
            public static int InitializeCount { get; private set; }
            public static int ActivateCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public LifecycleTrackingScreenNode() {
                Current = this;
            }

            public static void ResetState() {
                Current = null;
                StandbyCount = 0;
                LoadCount = 0;
                InitializeCount = 0;
                ActivateCount = 0;
                ReleaseCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }

            protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                LoadCount++;
                yield break;
            }

            protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                InitializeCount++;
                yield break;
            }

            protected override void Activate(TransitionHandle<INavNode> handle, IScope scope) {
                ActivateCount++;
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// Load が止まる ScreenNode
        /// </summary>
        public sealed class BlockingLifecycleTrackingScreenNode : ScreenNode {
            public static BlockingLifecycleTrackingScreenNode Current { get; private set; }

            public static int StandbyCount { get; private set; }
            public static int LoadCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public BlockingLifecycleTrackingScreenNode() {
                Current = this;
            }

            public static void ResetState() {
                Current = null;
                StandbyCount = 0;
                LoadCount = 0;
                ReleaseCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }

            protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                LoadCount++;
                while (true) {
                    yield return null;
                }
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// Standby 呼び出し回数を計測する最上位 Session
        /// </summary>
        public sealed class StandbyTrackingRootNode : SessionNode {
            public static int StandbyCount { get; private set; }

            public static void ResetState() {
                StandbyCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }
        }

        /// <summary>
        /// Standby 呼び出し回数を計測する SessionNode
        /// </summary>
        public sealed class StandbyTrackingSessionNode : SessionNode {
            public static int StandbyCount { get; private set; }

            public static void ResetState() {
                StandbyCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }
        }

        /// <summary>
        /// Standby 呼び出し回数を計測する ScreenNode
        /// </summary>
        public sealed class StandbyTrackingScreenNode : ScreenNode {
            public static int StandbyCount { get; private set; }

            public static void ResetState() {
                StandbyCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }
        }

        /// <summary>
        /// shared path の Standby / Release を計測する
        /// </summary>
        public sealed class SharedReleaseRootNode : SessionNode {
            public static int StandbyCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public static void ResetState() {
                StandbyCount = 0;
                ReleaseCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// 左側 SessionNode の Standby / Release を計測する
        /// </summary>
        public sealed class LeftReleaseSessionNode : SessionNode {
            public static int StandbyCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public static void ResetState() {
                StandbyCount = 0;
                ReleaseCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// 左側 ScreenNode の Standby / Release を計測する
        /// </summary>
        public sealed class LeftReleaseScreenNode : ScreenNode {
            public static int StandbyCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public static void ResetState() {
                StandbyCount = 0;
                ReleaseCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// 右側 SessionNode の Standby / Release を計測する
        /// </summary>
        public sealed class RightReleaseSessionNode : SessionNode {
            public static int StandbyCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public static void ResetState() {
                StandbyCount = 0;
                ReleaseCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// 右側 ScreenNode の Standby / Release を計測する
        /// </summary>
        public sealed class RightReleaseScreenNode : ScreenNode {
            public static int StandbyCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public static void ResetState() {
                StandbyCount = 0;
                ReleaseCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// Update回数を計測するScreenNode
        /// </summary>
        public sealed class TrackingScreenNode : ScreenNode {
            public static TrackingScreenNode Current { get; private set; }

            public static int StandbyCount { get; private set; }
            public int LoadCount { get; private set; }
            public int InitializeCount { get; private set; }
            public int ActivateCount { get; private set; }
            public int UpdateAlwaysCount { get; private set; }
            public int UpdateCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public TrackingScreenNode() {
                Current = this;
            }

            public static void ResetState() {
                Current = null;
                StandbyCount = 0;
                ReleaseCount = 0;
            }

            protected override void Standby(IScope scope) {
                StandbyCount++;
            }

            protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                LoadCount++;
                yield break;
            }

            protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                InitializeCount++;
                yield break;
            }

            protected override void Activate(TransitionHandle<INavNode> handle, IScope scope) {
                ActivateCount++;
            }

            protected override void UpdateAlways() {
                UpdateAlwaysCount++;
            }

            protected override void Update() {
                UpdateCount++;
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// 解除されるまで読み込みが終わらないScreenNode
        /// </summary>
        public sealed class BlockingLoadScreenNode : ScreenNode {
            public static BlockingLoadScreenNode Current { get; private set; }

            public static int LoadCount { get; private set; }
            public static int ReleaseCount { get; private set; }

            public BlockingLoadScreenNode() {
                Current = this;
            }

            public static void ResetState() {
                Current = null;
                LoadCount = 0;
                ReleaseCount = 0;
            }

            protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                LoadCount++;
                while (true) {
                    yield return null;
                }
            }

            protected override void Release() {
                ReleaseCount++;
            }
        }

        /// <summary>
        /// 遷移完了前に1フレーム待つ遷移
        /// </summary>
        private sealed class DelayedActivationTransition : ITransition {
            IEnumerator ITransition.TransitionRoutine(ITransitionResolver resolver, bool immediate) {
                resolver.Start();
                resolver.DeactivatePrev();
                yield return resolver.LoadNextRoutine();
                yield return null;
                resolver.UnloadPrev();
                resolver.ActivateNext();
                resolver.Finish();
            }
        }

        /// <summary>
        /// テスト前に静的状態を初期化
        /// </summary>
        [SetUp]
        public void SetUp() {
            TrackingScreenNode.ResetState();
            BlockingLoadScreenNode.ResetState();
            StandbyTrackingRootNode.ResetState();
            StandbyTrackingSessionNode.ResetState();
            StandbyTrackingScreenNode.ResetState();
            LifecycleTrackingRootNode.ResetState();
            LifecycleTrackingSessionNode.ResetState();
            LifecycleTrackingScreenNode.ResetState();
            BlockingLifecycleTrackingScreenNode.ResetState();
            SharedReleaseRootNode.ResetState();
            LeftReleaseSessionNode.ResetState();
            LeftReleaseScreenNode.ResetState();
            RightReleaseSessionNode.ResetState();
            RightReleaseScreenNode.ResetState();
        }

        /// <summary>
        /// SetRoot未設定のままBuildすると例外になることを検証
        /// </summary>
        [Test]
        public void Build_WithoutSetRoot_ShouldThrowInvalidOperationException() {
            var builder = NavigationEngineBuilder.Create();

            Assert.Throws<InvalidOperationException>(() => builder.Build());
        }

        /// <summary>
        /// Router未設定でもBuildできることを検証
        /// </summary>
        [Test]
        public void Build_WithoutRouter_ShouldSucceed() {
            var engine = default(NavigationEngine);
            try {
                engine = CreateBuilder<TestScreenNode>().Build();
                Assert.That(engine, Is.Not.Null);
            }
            finally {
                engine?.Dispose();
            }
        }

        /// <summary>
        /// Build しただけでは Standby されないことを検証
        /// </summary>
        [Test]
        public void Build_ShouldNotStandbyNodesUntilTheyAreUsed() {
            var engine = default(NavigationEngine);
            try {
                engine = CreateBuilder<StandbyTrackingRootNode, StandbyTrackingSessionNode, StandbyTrackingScreenNode>().Build();

                Assert.That(StandbyTrackingRootNode.StandbyCount, Is.EqualTo(0));
                Assert.That(StandbyTrackingSessionNode.StandbyCount, Is.EqualTo(0));
                Assert.That(StandbyTrackingScreenNode.StandbyCount, Is.EqualTo(0));
            }
            finally {
                engine?.Dispose();
            }
        }

        /// <summary>
        /// 進行中のWarmUpがDisposeで中断として終端することを検証
        /// </summary>
        [Test]
        public void Dispose_ShouldAbortPendingWarmUpHandle() {
            var engine = default(NavigationEngine);
            try {
                engine = CreateBuilder<LifecycleTrackingRootNode, LifecycleTrackingSessionNode, BlockingLifecycleTrackingScreenNode>().Build();

                var handle = engine.WarmUp(ScreenNodeId, NavNodeWarmUpLevel.Loaded);
                engine.Tick();

                Assert.That(BlockingLifecycleTrackingScreenNode.LoadCount, Is.EqualTo(1));
                Assert.That(handle.IsDone, Is.False);

                engine.Dispose();
                engine = null;

                Assert.That(handle.IsDone, Is.True);
                Assert.That(handle.Exception, Is.TypeOf<OperationCanceledException>());
                Assert.That(LifecycleTrackingRootNode.ReleaseCount, Is.EqualTo(1));
                Assert.That(LifecycleTrackingSessionNode.ReleaseCount, Is.EqualTo(1));
                Assert.That(BlockingLifecycleTrackingScreenNode.ReleaseCount, Is.EqualTo(1));
            }
            finally {
                engine?.Dispose();
            }
        }

        /// <summary>
        /// 進行中の遷移がDispose/Shutdownで安全に中断されることを検証
        /// </summary>
        [Test]
        public void Dispose_ShouldAbortPendingTransitionHandle() {
            var engine = default(NavigationEngine);
            try {
                engine = CreateBuilder<LifecycleTrackingRootNode, LifecycleTrackingSessionNode, BlockingLifecycleTrackingScreenNode>().Build();

                var handle = engine.TransitionTo<BlockingLifecycleTrackingScreenNode>(ScreenNodeId, null, transition: new DelayedActivationTransition());
                engine.Tick();

                Assert.That(BlockingLifecycleTrackingScreenNode.LoadCount, Is.EqualTo(1));
                Assert.That(handle.IsDone, Is.False);
                Assert.That(LifecycleTrackingRootNode.ReleaseCount, Is.EqualTo(0));
                Assert.That(LifecycleTrackingSessionNode.ReleaseCount, Is.EqualTo(0));
                Assert.That(BlockingLifecycleTrackingScreenNode.ReleaseCount, Is.EqualTo(0));

                engine.Dispose();
                engine = null;

                Assert.That(handle.IsDone, Is.True);
                Assert.That(handle.Exception, Is.TypeOf<OperationCanceledException>());
                Assert.That(LifecycleTrackingRootNode.ReleaseCount, Is.EqualTo(1));
                Assert.That(LifecycleTrackingSessionNode.ReleaseCount, Is.EqualTo(1));
                Assert.That(BlockingLifecycleTrackingScreenNode.ReleaseCount, Is.EqualTo(1));
            }
            finally {
                engine?.Dispose();
            }
        }

        /// <summary>
        /// WarmUp で親の Load / Initialize に依存しないことを検証
        /// </summary>
        [Test]
        public void WarmUp_ShouldStandbyPathLoadTargetOnlyAndSkipInitialize() {
            var engine = default(NavigationEngine);
            try {
                engine = CreateBuilder<LifecycleTrackingRootNode, LifecycleTrackingSessionNode, LifecycleTrackingScreenNode>().Build();

                var handle = engine.WarmUp(ScreenNodeId, NavNodeWarmUpLevel.Loaded);
                engine.Tick();

                Assert.That(LifecycleTrackingRootNode.StandbyCount, Is.EqualTo(1));
                Assert.That(LifecycleTrackingSessionNode.StandbyCount, Is.EqualTo(1));
                Assert.That(LifecycleTrackingScreenNode.StandbyCount, Is.EqualTo(1));
                Assert.That(LifecycleTrackingRootNode.LoadCount, Is.EqualTo(0));
                Assert.That(LifecycleTrackingRootNode.InitializeCount, Is.EqualTo(0));
                Assert.That(LifecycleTrackingSessionNode.LoadCount, Is.EqualTo(0));
                Assert.That(LifecycleTrackingSessionNode.InitializeCount, Is.EqualTo(0));
                Assert.That(LifecycleTrackingScreenNode.LoadCount, Is.EqualTo(1));
                Assert.That(LifecycleTrackingScreenNode.InitializeCount, Is.EqualTo(0));
                Assert.That(handle.IsDone, Is.True);

                handle.Dispose();
                Assert.That(LifecycleTrackingRootNode.ReleaseCount, Is.EqualTo(1));
                Assert.That(LifecycleTrackingSessionNode.ReleaseCount, Is.EqualTo(1));
                Assert.That(LifecycleTrackingScreenNode.ReleaseCount, Is.EqualTo(1));
            }
            finally {
                engine?.Dispose();
            }
        }

        /// <summary>
        /// 共有親を持つ複数 WarmUp で親が保持されることを検証
        /// </summary>
        [Test]
        public void WarmUp_ShouldKeepSharedParentUntilAllBranchesAreReleased() {
            var engine = default(NavigationEngine);
            try {
                engine = CreateBranchingBuilder<SharedReleaseRootNode, LeftReleaseSessionNode, LeftReleaseScreenNode, RightReleaseSessionNode, RightReleaseScreenNode>().Build();

                using var warmUpLeftScreenNodeId = engine.WarmUp(LeftScreenNodeId, NavNodeWarmUpLevel.Loaded);
                engine.Tick();
                using var warmUpRightScreenNodeId = engine.WarmUp(RightScreenNodeId, NavNodeWarmUpLevel.Loaded);
                engine.Tick();

                Assert.That(SharedReleaseRootNode.StandbyCount, Is.EqualTo(1));
                Assert.That(LeftReleaseSessionNode.StandbyCount, Is.EqualTo(1));
                Assert.That(LeftReleaseScreenNode.StandbyCount, Is.EqualTo(1));
                Assert.That(RightReleaseSessionNode.StandbyCount, Is.EqualTo(1));
                Assert.That(RightReleaseScreenNode.StandbyCount, Is.EqualTo(1));

                warmUpLeftScreenNodeId.Dispose();

                Assert.That(SharedReleaseRootNode.ReleaseCount, Is.EqualTo(0));
                Assert.That(LeftReleaseSessionNode.ReleaseCount, Is.EqualTo(1));
                Assert.That(LeftReleaseScreenNode.ReleaseCount, Is.EqualTo(1));
                Assert.That(RightReleaseSessionNode.ReleaseCount, Is.EqualTo(0));
                Assert.That(RightReleaseScreenNode.ReleaseCount, Is.EqualTo(0));

                warmUpRightScreenNodeId.Dispose();

                Assert.That(SharedReleaseRootNode.ReleaseCount, Is.EqualTo(1));
                Assert.That(RightReleaseSessionNode.ReleaseCount, Is.EqualTo(1));
                Assert.That(RightReleaseScreenNode.ReleaseCount, Is.EqualTo(1));
            }
            finally {
                engine?.Dispose();
            }
        }

        /// <summary>
        /// Running 中の Node を ReleaseWarmUp しても Release されないことを検証
        /// </summary>
        [Test]
        public void ReleaseWarmUp_ShouldNotReleaseRunningNodePath() {
            var engine = default(NavigationEngine);
            try {
                engine = CreateBuilder<LifecycleTrackingRootNode, LifecycleTrackingSessionNode, LifecycleTrackingScreenNode>().Build();

                using var warmUpScreenNodeId = engine.WarmUp(ScreenNodeId, NavNodeWarmUpLevel.Loaded);
                engine.Tick();

                var transitionHandle = engine.TransitionTo<LifecycleTrackingScreenNode>(ScreenNodeId, null, transition: new DelayedActivationTransition());
                engine.Tick();
                engine.Tick();

                Assert.That(transitionHandle.IsDone, Is.True);

                warmUpScreenNodeId.Dispose();

                Assert.That(LifecycleTrackingRootNode.ReleaseCount, Is.EqualTo(0));
                Assert.That(LifecycleTrackingSessionNode.ReleaseCount, Is.EqualTo(0));
                Assert.That(LifecycleTrackingScreenNode.ReleaseCount, Is.EqualTo(0));
            }
            finally {
                engine?.Dispose();
            }
        }

        /// <summary>
        /// UpdateAlwaysとUpdateの呼び分けを検証
        /// </summary>
        [Test]
        public void UpdateAlways_ShouldRunBeforeUpdate_WhenNodeIsNotActiveYet() {
            var engine = default(NavigationEngine);
            try {
                engine = CreateBuilder<TrackingScreenNode>().Build();

                var handle = engine.TransitionTo<TrackingScreenNode>(ScreenNodeId, null, transition: new DelayedActivationTransition());
                var screen = TrackingScreenNode.Current;

                Assert.That(screen, Is.Not.Null);
                Assert.That(((INavNode)screen).IsActive, Is.False);
                Assert.That(screen.LoadCount, Is.EqualTo(0));
                Assert.That(screen.InitializeCount, Is.EqualTo(0));
                Assert.That(screen.ActivateCount, Is.EqualTo(0));
                Assert.That(screen.UpdateAlwaysCount, Is.EqualTo(0));
                Assert.That(screen.UpdateCount, Is.EqualTo(0));

                engine.Tick();

                Assert.That(screen.LoadCount, Is.EqualTo(1));
                Assert.That(screen.InitializeCount, Is.EqualTo(1));
                Assert.That(screen.ActivateCount, Is.EqualTo(0));
                Assert.That(screen.UpdateAlwaysCount, Is.EqualTo(1));
                Assert.That(screen.UpdateCount, Is.EqualTo(0));
                Assert.That(((INavNode)screen).IsActive, Is.False);
                Assert.That(handle.IsDone, Is.False);

                engine.Tick();

                Assert.That(screen.ActivateCount, Is.EqualTo(1));
                Assert.That(screen.UpdateAlwaysCount, Is.EqualTo(2));
                Assert.That(screen.UpdateCount, Is.EqualTo(1));
                Assert.That(((INavNode)screen).IsActive, Is.True);
                Assert.That(handle.IsDone, Is.True);
            }
            finally {
                engine?.Dispose();
            }
        }

        [Test]
        public void WarmUpCompletion_ResumesDuringEngineTick() {
            using var system = CreateBuilder<TestScreenNode>().Build();
            using var handle = system.WarmUp(ScreenNodeId, NavNodeWarmUpLevel.Loaded);
            var resumed = false;
            var awaiter = handle.GetAwaiter();
            awaiter.OnCompleted(() => resumed = true);

            Assert.That(resumed, Is.False);
            system.Tick();

            Assert.That(resumed, Is.True);
            awaiter.GetResult();
        }

        [Test]
        public void NodeFactories_PassDependenciesAndCreateDynamicNodeOnce() {
            const int dynamicId = 100;
            var dependency = new object();
            var dynamicCreations = 0;
            var builder = NavigationEngineBuilder.Create()
                .SetRoot(RootNodeId, () => new TestRootNode(), root =>
                    root.AddSession(SessionNodeId, () => new TestSessionNode(), session =>
                        session.AddScreen(ScreenNodeId, () => new FactoryScreenNode(dependency))))
                .RegisterDynamicNode(dynamicId, () => {
                    dynamicCreations++;
                    return new FactoryScreenNode(dependency);
                });

            Assert.That(dynamicCreations, Is.Zero);
            using var system = builder.Build();
            Assert.That(system.TryGetNode<FactoryScreenNode>(ScreenNodeId, out var screen), Is.True);
            Assert.That(screen.Dependency, Is.SameAs(dependency));
            Complete(system, system.TransitionTo(ScreenNodeId));
            Complete(system, system.TransitionTo(dynamicId));
            Assert.That(system.GetCurrentNode(), Is.TypeOf<FactoryScreenNode>());
            Assert.That(((FactoryScreenNode)system.GetCurrentNode()).Dependency, Is.SameAs(dependency));
            Complete(system, system.Back());
            Complete(system, system.TransitionTo(dynamicId));
            Assert.That(dynamicCreations, Is.EqualTo(1));
        }

        private sealed class FactoryScreenNode : ScreenNode {
            public FactoryScreenNode(object dependency) {
                Dependency = dependency;
            }

            public object Dependency { get; }
        }

        /// <summary>
        /// Screen と動的 Node が所属 Session の Resolver を借用することを検証する
        /// </summary>
        [Test]
        public void DynamicScreen_UsesSessionResolverWithAndWithoutWarmUp() {
            const int dynamicId = 100;
            using var system = CreateBranchingBuilder<TestRootNode, ResolverSessionNode, TestScreenNode, ResolverSessionNode, TestScreenNode>()
                .RegisterDynamicNode<TestScreenNode>(dynamicId)
                .Build();

            Complete(system, system.TransitionTo(LeftScreenNodeId));
            Assert.That(system.TryGetNode<ResolverSessionNode>(LeftSessionNodeId, out var leftSession), Is.True);
            Assert.That(system.GetCurrentNode().Resolver, Is.SameAs(leftSession.Resolver));
            var leftService = leftSession.Resolver.Resolve<SessionService>();

            using var warmUp = system.WarmUp(dynamicId, NavNodeWarmUpLevel.Initialized);
            system.Tick();
            Assert.That(warmUp.Exception, Is.Null);
            Assert.That(system.TryGetNode<TestScreenNode>(dynamicId, out var dynamicNode), Is.True);
            Assert.That(dynamicNode.Resolver, Is.SameAs(leftSession.Resolver));
            Complete(system, system.TransitionTo(dynamicId));
            Complete(system, system.Back());
            Assert.That(leftService.IsDisposed, Is.False);

            Complete(system, system.TransitionTo(RightScreenNodeId));
            Assert.That(leftService.IsDisposed, Is.True);
            Assert.That(system.TryGetNode<ResolverSessionNode>(RightSessionNodeId, out var rightSession), Is.True);
            Complete(system, system.TransitionTo(dynamicId));
            Assert.That(system.GetCurrentNode(), Is.SameAs(dynamicNode));
            Assert.That(dynamicNode.Resolver, Is.SameAs(rightSession.Resolver));
            var rightService = rightSession.Resolver.Resolve<SessionService>();
            Assert.That(rightService, Is.Not.SameAs(leftService));

            Complete(system, system.Back());
            Assert.That(dynamicNode.Resolver, Is.Null);
            Assert.That(rightService.IsDisposed, Is.False);
        }

#if USE_VCONTAINER
        /// <summary>
        /// VContainer の登録と解決を直接使い、外部 Resolver の所有権を維持することを検証する
        /// </summary>
        [Test]
        public void RootSession_SupportsDirectScreenAndBorrowsExternalResolver() {
            var sharedService = new object();
            var builder = new ContainerBuilder();
            builder.RegisterInstance(sharedService);
            using var external = builder.Build();
            using var system = NavigationEngineBuilder.Create()
                .SetRoot<ResolverSessionNode>(RootNodeId, root => root.AddScreen<TestScreenNode>(ScreenNodeId))
                .Build(external);

            Complete(system, system.TransitionTo(ScreenNodeId));
            Assert.That(system.TryGetNode<ResolverSessionNode>(RootNodeId, out var rootSession), Is.True);
            var resolver = system.GetCurrentNode().Resolver;
            Assert.That(resolver, Is.SameAs(rootSession.Resolver));
            Assert.That(resolver.Resolve<object>(), Is.SameAs(sharedService));
            var sessionService = resolver.Resolve<SessionService>();

            system.Dispose();
            Assert.That(sessionService.IsDisposed, Is.True);
            Assert.That(external.Resolve<object>(), Is.SameAs(sharedService));
        }

#endif

        /// <summary>
        /// 入れ子の Session が独立したコンテナを所有し、Screen は最も近い Session を参照することを検証する
        /// </summary>
        [Test]
        public void NestedSessions_OwnTheirResolversAndShareNearestWithScreen() {
            using var system = NavigationEngineBuilder.Create()
                .SetRoot<TestRootNode>(RootNodeId, root => root.AddSession<ResolverSessionNode>(LeftSessionNodeId, outer =>
                    outer.AddScreen<TestScreenNode>(LeftScreenNodeId)
                        .AddSession<ResolverSessionNode>(RightSessionNodeId, inner => inner.AddScreen<TestScreenNode>(RightScreenNodeId))))
                .Build();

            Complete(system, system.TransitionTo(RightScreenNodeId));
            Assert.That(system.TryGetNode<ResolverSessionNode>(LeftSessionNodeId, out var outer), Is.True);
            Assert.That(system.TryGetNode<ResolverSessionNode>(RightSessionNodeId, out var inner), Is.True);
            Assert.That(system.GetCurrentNode().Resolver, Is.SameAs(inner.Resolver));
            Assert.That(inner.Resolver, Is.Not.SameAs(outer.Resolver));
            var outerService = outer.Resolver.Resolve<SessionService>();
            var innerService = inner.Resolver.Resolve<SessionService>();

            Complete(system, system.TransitionTo(LeftScreenNodeId));
            Assert.That(system.GetCurrentNode().Resolver, Is.SameAs(outer.Resolver));
            Assert.That(innerService.IsDisposed, Is.True);
            Assert.That(outerService.IsDisposed, Is.False);
        }

        /// <summary>
        /// Session 固有のサービスを登録するテスト用ノード
        /// </summary>
        private sealed class ResolverSessionNode : SessionNode {
#if USE_VCONTAINER
            /// <inheritdoc/>
            protected override void Configure(IContainerBuilder builder) {
                builder.Register(_ => new SessionService(), Lifetime.Scoped);
            }
#else
            /// <inheritdoc/>
            protected override void Configure(IServiceRegistry registry) {
                registry.Register(_ => new SessionService());
            }
#endif
        }

        /// <summary>
        /// Session 終了時の破棄を記録するテスト用サービス
        /// </summary>
        private sealed class SessionService : IDisposable {
            /// <summary>破棄済みか</summary>
            public bool IsDisposed { get; private set; }

            /// <inheritdoc/>
            public void Dispose() => IsDisposed = true;
        }

        [Test]
        public void DynamicNode_ReturnsToEachParentAndKeepsFixedHistory() {
            const int dynamicId = 100;
            var router = new NavNodeStackRouter();
            using var system = CreateBranchingBuilder<TestRootNode, TestSessionNode, TestScreenNode, TestSessionNode, TestScreenNode>()
                .SetRouter(router)
                .RegisterDynamicNode<TestScreenNode>(dynamicId, RootNodeId)
                .Build();

            Complete(system, system.TransitionTo(LeftScreenNodeId));
            Complete(system, system.TransitionTo(dynamicId));
            var dynamicNode = system.GetCurrentNode();
            Assert.That(dynamicNode.Parent.NodeId, Is.EqualTo(LeftScreenNodeId));
            Complete(system, system.Back());
            Assert.That(system.CurrentNodeId, Is.EqualTo(LeftScreenNodeId));
            Assert.That(dynamicNode.Parent, Is.Null);

            Complete(system, system.TransitionToPath(RightScreenNodeId, new[] { dynamicId }));
            Assert.That(system.GetCurrentNode(), Is.SameAs(dynamicNode));
            Assert.That(dynamicNode.Parent.NodeId, Is.EqualTo(RightScreenNodeId));
            Complete(system, system.Back(2));
            Assert.That(system.CurrentNodeId, Is.EqualTo(LeftScreenNodeId));
        }

        [Test]
        public void FailedTransition_RestoresPreviousNodeAndDoesNotCommitHistory() {
            const int dynamicId = 100;
            using var system = CreateBranchingBuilder<TestRootNode, TestSessionNode, TestScreenNode, TestSessionNode, TestScreenNode>()
                .SetRouter(new NavNodeStackRouter())
                .RegisterDynamicNode<TestScreenNode>(dynamicId)
                .Build();

            Complete(system, system.TransitionTo(LeftScreenNodeId));
            var previous = system.GetCurrentNode();
            var failed = system.TransitionToPath(RightScreenNodeId, new[] { dynamicId }, transition: new FailingTransition());
            TickUntilDone(system, failed);

            Assert.That(failed.Exception, Is.TypeOf<InvalidOperationException>());
            Assert.That(system.GetCurrentNode(), Is.SameAs(previous));
            Assert.That(previous.IsActive, Is.True);
            Assert.That(system.Back().Exception, Is.Not.Null);
            Assert.That(system.TryGetNode<INavNode>(dynamicId, out var dynamicNode), Is.True);
            Assert.That(dynamicNode.Parent, Is.Null);
            Complete(system, system.TransitionTo(dynamicId));
        }

        [Test]
        public void DynamicWarmUp_UsesSessionOwnershipWithoutAttachingTheNode() {
            const int dynamicId = 100;
            using var system = CreateBranchingBuilder<TestRootNode, TestSessionNode, TestScreenNode, TestSessionNode, TestScreenNode>()
                .RegisterDynamicNode<TestScreenNode>(dynamicId)
                .Build();

            Complete(system, system.TransitionTo(LeftScreenNodeId));
            using var warmUp = system.WarmUp(dynamicId, NavNodeWarmUpLevel.Initialized);
            system.Tick();
            Assert.That(warmUp.IsDone, Is.True);
            Assert.That(warmUp.Exception, Is.Null);
            Assert.That(system.TryGetNode<INavNode>(dynamicId, out var node), Is.True);
            Assert.That(node.Parent, Is.Null);

            Complete(system, system.TransitionTo(dynamicId));
            Complete(system, system.Back());
            Assert.That(node.Parent, Is.Null);
            Complete(system, system.TransitionTo(RightScreenNodeId));
            Complete(system, system.TransitionTo(dynamicId));
            Assert.That(node.Parent.NodeId, Is.EqualTo(RightScreenNodeId));
        }

        [Test]
        public void Refresh_RecreatesOnlyTheSelectedPartOfThePath() {
            using var system = CreateBuilder<LifecycleTrackingRootNode, LifecycleTrackingSessionNode, LifecycleTrackingScreenNode>().Build();
            Complete(system, system.TransitionTo(ScreenNodeId));

            Complete(system, system.TransitionTo(ScreenNodeId, new NavigationTransitionOptions(refresh: true, refreshBaseNodeId: ScreenNodeId)));

            Assert.That(LifecycleTrackingScreenNode.LoadCount, Is.EqualTo(2));
            Assert.That(LifecycleTrackingSessionNode.LoadCount, Is.EqualTo(1));
            Assert.That(LifecycleTrackingRootNode.LoadCount, Is.EqualTo(1));
        }

        [Test]
        public void FailedWarmUp_CanBeRetriedAndUsedByTransition() {
            using var system = CreateBuilder<RetryLoadScreenNode>().Build();
            Assert.That(system.TryGetNode<RetryLoadScreenNode>(ScreenNodeId, out var node), Is.True);
            node.FailNextLoad = true;

            using var failed = system.WarmUp(ScreenNodeId, NavNodeWarmUpLevel.Loaded);
            system.Tick();
            Assert.That(failed.Exception, Is.TypeOf<InvalidOperationException>());

            using var retry = system.WarmUp(ScreenNodeId, NavNodeWarmUpLevel.Initialized);
            system.Tick();
            Assert.That(retry.IsDone, Is.True);
            Assert.That(retry.Exception, Is.Null);

            Complete(system, system.TransitionTo(ScreenNodeId, transition: new CrossTransition()));
            Assert.That(node.LoadCount, Is.EqualTo(2));
            Assert.That(node.InitializeCount, Is.EqualTo(1));
        }

        [Test]
        public void CanceledTransition_RestoresPreviousNodeAndReleasesDynamicParent() {
            const int dynamicId = 100;
            using var system = CreateBuilder<TestScreenNode>().RegisterDynamicNode<BlockingLifecycleTrackingScreenNode>(dynamicId).Build();
            Complete(system, system.TransitionTo(ScreenNodeId));
            using var cancellation = new CancellationTokenSource();

            var handle = system.TransitionTo(dynamicId, ct: cancellation.Token);
            system.Tick();
            Assert.That(handle.IsDone, Is.False);
            cancellation.Cancel();
            TickUntilDone(system, handle);

            Assert.That(handle.Exception, Is.TypeOf<OperationCanceledException>());
            Assert.That(system.CurrentNodeId, Is.EqualTo(ScreenNodeId));
            Assert.That(system.GetCurrentNode().IsActive, Is.True);
            Assert.That(system.TryGetNode<INavNode>(dynamicId, out var dynamicNode), Is.True);
            Assert.That(dynamicNode.Parent, Is.Null);
        }

        [Test]
        public void FailedTransition_ReleasesInputAfterRestorationAndRebuildsWarmUp() {
            using var system = CreateBranchingBuilder<TestRootNode, TestSessionNode, TestScreenNode, TestSessionNode, RetryLoadScreenNode>()
                .Build();
            Complete(system, system.TransitionTo(LeftScreenNodeId));
            var previous = system.GetCurrentNode();
            using var warmUp = system.WarmUp(RightScreenNodeId, NavNodeWarmUpLevel.Initialized);
            system.Tick();
            Assert.That(warmUp.Exception, Is.Null);

            var blocker = new RestorationInputBlocker(previous);
            var failed = system.TransitionTo(RightScreenNodeId, transition: new FailingTransition(), effects: new[] { blocker });
            TickUntilDone(system, failed);

            Assert.That(failed.Exception, Is.TypeOf<InvalidOperationException>());
            Assert.That(blocker.PreviousWasActiveAtEnd, Is.True);
            Assert.That(warmUp.Exception, Is.Null);
            Assert.That(system.TryGetNode<RetryLoadScreenNode>(RightScreenNodeId, out var node), Is.True);
            Assert.That(node.InitializeCount, Is.EqualTo(2));
            Complete(system, system.TransitionTo(RightScreenNodeId));
            Assert.That(node.InitializeCount, Is.EqualTo(2));
        }

        private sealed class RestorationInputBlocker : ITransitionInputBlocker {
            private readonly INavNode _previous;

            public RestorationInputBlocker(INavNode previous) {
                _previous = previous;
            }

            public bool PreviousWasActiveAtEnd { get; private set; }

            public void BeginTransition() { }
            public void Update() { }
            public IEnumerator EnterEffectRoutine() { yield break; }
            public IEnumerator ExitEffectRoutine() { yield break; }

            public void EndTransition() {
                PreviousWasActiveAtEnd = _previous.IsActive;
            }
        }

        private sealed class RetryLoadScreenNode : ScreenNode {
            public bool FailNextLoad { get; set; }
            public int LoadCount { get; private set; }
            public int InitializeCount { get; private set; }

            protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                LoadCount++;
                if (FailNextLoad) {
                    FailNextLoad = false;
                    throw new InvalidOperationException("Load failed.");
                }

                yield break;
            }

            protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                InitializeCount++;
                yield break;
            }
        }

        private sealed class FailingTransition : ITransition {
            public IEnumerator TransitionRoutine(ITransitionResolver resolver, bool immediate = false) {
                resolver.Start();
                resolver.DeactivatePrev();
                yield return resolver.ClosePrevRoutine(true);
                resolver.UnloadPrev();
                yield return resolver.LoadNextRoutine();
                throw new InvalidOperationException("Transition failed.");
            }
        }

        private static void Complete(NavigationEngine system, TransitionHandle<INavNode> handle) {
            TickUntilDone(system, handle);
            Assert.That(handle.Exception, Is.Null);
        }

        private static void TickUntilDone(NavigationEngine system, TransitionHandle<INavNode> handle) {
            for (var i = 0; i < 20 && !handle.IsDone; i++) {
                system.Tick();
            }

            Assert.That(handle.IsDone, Is.True);
        }

        /// <summary>
        /// テスト用のツリー構築
        /// </summary>
        private static NavigationEngineBuilder CreateBuilder<TScreen>()
            where TScreen : ScreenNode, new() {
            return CreateBuilder<TestRootNode, TestSessionNode, TScreen>();
        }

        /// <summary>
        /// テスト用のツリー構築
        /// </summary>
        private static NavigationEngineBuilder CreateBuilder<TRoot, TSession, TScreen>()
            where TRoot : SessionNode, new()
            where TSession : SessionNode, new()
            where TScreen : ScreenNode, new() {
            return NavigationEngineBuilder.Create()
                .SetRoot<TRoot>(RootNodeId, root =>
                    root.AddSession<TSession>(SessionNodeId, session =>
                        session.AddScreen<TScreen>(ScreenNodeId)));
        }

        /// <summary>
        /// 2系統の branch を持つテスト用のツリー構築
        /// </summary>
        private static NavigationEngineBuilder CreateBranchingBuilder<TRoot, TLeftSession, TLeftScreen, TRightSession, TRightScreen>()
            where TRoot : SessionNode, new()
            where TLeftSession : SessionNode, new()
            where TLeftScreen : ScreenNode, new()
            where TRightSession : SessionNode, new()
            where TRightScreen : ScreenNode, new() {
            return NavigationEngineBuilder.Create()
                .SetRoot<TRoot>(RootNodeId, root =>
                    root.AddSession<TLeftSession>(LeftSessionNodeId, left =>
                            left.AddScreen<TLeftScreen>(LeftScreenNodeId))
                        .AddSession<TRightSession>(RightSessionNodeId, right =>
                            right.AddScreen<TRightScreen>(RightScreenNodeId)));
        }
    }
}
