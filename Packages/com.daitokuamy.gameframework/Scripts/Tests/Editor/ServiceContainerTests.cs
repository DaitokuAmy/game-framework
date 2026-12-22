#if !USE_VCONTAINER
using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameFramework.Tests {
    /// <summary>
    /// 標準コンテナの遅延解決と所有権を検証する
    /// </summary>
    public sealed class ServiceContainerTests {
        [Test]
        public void Resolve_CreatesDependenciesLazilyAndDisposesInReverseOrder() {
            var disposed = new List<string>();
            using var container = new ServiceContainer();
            container.Register(resolver => new Consumer(resolver.Resolve<Dependency>(), disposed));
            container.Register(_ => new Dependency("dependency", disposed));
            Assert.That(disposed, Is.Empty);

            var consumer = container.Resolve<Consumer>();
            Assert.That(container.Resolve<Consumer>(), Is.SameAs(consumer));
            Assert.That(container.Resolve<Dependency>(), Is.SameAs(consumer.Dependency));

            container.Dispose();

            Assert.That(disposed, Is.EqualTo(new[] { "consumer", "dependency" }));
        }

        [Test]
        public void Child_OverridesLocallyAndCreatesParentServicesUsingParentResolver() {
            var disposed = new List<string>();
            using var parent = new ServiceContainer();
            parent.Register(resolver => new Consumer(resolver.Resolve<Dependency>(), disposed));
            parent.Register(_ => new Dependency("parent", disposed));
            using var child = new ServiceContainer(parent);
            child.Register(_ => new Dependency("child", disposed));

            var childDependency = child.Resolve<Dependency>();
            var parentConsumer = child.Resolve<Consumer>();
            Assert.That(parentConsumer, Is.SameAs(parent.Resolve<Consumer>()));
            Assert.That(parentConsumer.Dependency, Is.SameAs(parent.Resolve<Dependency>()));
            Assert.That(childDependency, Is.Not.SameAs(parentConsumer.Dependency));

            child.Dispose();
            Assert.That(disposed, Is.EqualTo(new[] { "child" }));
            parent.Dispose();
            Assert.That(disposed, Is.EqualTo(new[] { "child", "consumer", "parent" }));
        }

        [Test]
        public void Dispose_ContinuesAfterFailureAndLeavesBorrowedInstancesAlone() {
            var disposed = new List<string>();
            using var container = new ServiceContainer();
            container.RegisterInstance(new Dependency("borrowed", disposed));
            container.RegisterInstance<IDisposable>(new Dependency("owned", disposed), ownsInstance: true);
            container.RegisterInstance<ActionDisposable>(new ActionDisposable(() => throw new InvalidOperationException("dispose")),
                ownsInstance: true);

            var failure = Assert.Throws<AggregateException>(() => container.Dispose());

            Assert.That(failure.InnerExceptions, Has.Count.EqualTo(1));
            Assert.That(disposed, Is.EqualTo(new[] { "owned" }));
            Assert.Throws<ObjectDisposedException>(() => container.Resolve<Dependency>());
        }

        [Test]
        public void Resolve_ReportsCyclesAndAllowsRetryAfterFactoryFailure() {
            using var container = new ServiceContainer();
            var attempts = 0;
            container.Register<object>(resolver => ++attempts == 1 ? resolver.Resolve<object>() : new object());

            var failure = Assert.Throws<InvalidOperationException>(() => container.Resolve<object>());
            Assert.That(failure.Message, Does.Contain("Object -> Object"));
            Assert.That(container.Resolve<object>(), Is.SameAs(container.Resolve<object>()));
            Assert.That(attempts, Is.EqualTo(2));
        }

        /// <summary>
        /// 指定された処理を破棄時に実行するテスト用リソース
        /// </summary>
        private sealed class ActionDisposable : IDisposable {
            private readonly Action _dispose;

            /// <summary>
            /// 破棄時に実行する処理を設定する
            /// </summary>
            internal ActionDisposable(Action dispose) => _dispose = dispose;

            /// <inheritdoc/>
            public void Dispose() => _dispose();
        }

        /// <summary>
        /// 破棄結果を記録するテスト用サービス
        /// </summary>
        private sealed class Dependency : IDisposable {
            private readonly string _name;
            private readonly List<string> _disposed;

            /// <summary>
            /// 識別名と破棄結果の記録先を設定する
            /// </summary>
            internal Dependency(string name, List<string> disposed) {
                _name = name;
                _disposed = disposed;
            }

            /// <inheritdoc/>
            public void Dispose() => _disposed.Add(_name);
        }

        /// <summary>
        /// 別のサービスを参照し、破棄結果を記録するテスト用サービス
        /// </summary>
        private sealed class Consumer : IDisposable {
            private readonly List<string> _disposed;

            /// <summary>解決された依存サービス</summary>
            internal Dependency Dependency { get; }

            /// <summary>
            /// 依存先と破棄結果の記録先を設定する
            /// </summary>
            internal Consumer(Dependency dependency, List<string> disposed) {
                Dependency = dependency;
                _disposed = disposed;
            }

            /// <inheritdoc/>
            public void Dispose() => _disposed.Add("consumer");
        }
    }
}
#endif