#if !USE_VCONTAINER
using System;
using System.Collections.Generic;

namespace GameFramework {
    /// <summary>
    /// 親への委譲と遅延生成に対応するサービスコンテナ
    /// </summary>
    /// <remarks>登録、解決、破棄は同じスレッドで行う</remarks>
    public sealed class ServiceContainer : IServiceResolver, IServiceRegistry, IDisposable {
        /// <summary>
        /// サービスの生成方法と解決状態を保持する
        /// </summary>
        private sealed class Registration {
            /// <summary>初回解決時に呼ぶ生成処理</summary>
            internal Func<IServiceResolver, object> Create { get; }
            /// <summary>登録済みまたは生成済みのインスタンス</summary>
            internal object Instance { get; set; }
            /// <summary>生成処理を実行中か</summary>
            internal bool IsCreating { get; set; }

            /// <summary>
            /// ファクトリまたは生成済みインスタンスを保持する
            /// </summary>
            internal Registration(Func<IServiceResolver, object> create, object instance) {
                Create = create;
                Instance = instance;
            }
        }

        private readonly IServiceResolver _parent;
        private readonly Dictionary<Type, Registration> _registrations = new();
        private readonly List<IDisposable> _owned = new();
        private readonly List<Type> _resolutionPath = new();
        private bool _sealed;
        private bool _disposed;

        /// <summary>
        /// 借用する親 Resolver を指定してコンテナを生成する
        /// </summary>
        public ServiceContainer(IServiceResolver parent = null) {
            _parent = parent;
        }

        /// <inheritdoc/>
        public void Register<T>(Func<IServiceResolver, T> create) where T : class {
            if (create == null) {
                throw new ArgumentNullException(nameof(create));
            }

            Add(typeof(T), new Registration(create, null));
        }

        /// <inheritdoc/>
        public void RegisterInstance<T>(T instance, bool ownsInstance = false) where T : class {
            if (instance == null) {
                throw new ArgumentNullException(nameof(instance));
            }

            Add(typeof(T), new Registration(null, instance));
            if (ownsInstance) {
                Track(instance);
            }
        }

        /// <summary>
        /// 登録を完了して解決専用にする
        /// </summary>
        public void Seal() {
            ThrowIfDisposed();
            _sealed = true;
        }

        /// <inheritdoc/>
        public T Resolve<T>() where T : class {
            Seal();
            var type = typeof(T);
            if (!_registrations.TryGetValue(type, out var registration)) {
                return _parent != null
                    ? _parent.Resolve<T>()
                    : throw new InvalidOperationException($"Service '{type.FullName}' is not registered.");
            }

            if (registration.Instance != null) {
                return (T)registration.Instance;
            }

            if (registration.IsCreating) {
                var path = _resolutionPath.ConvertAll(item => item.Name);
                path.Add(type.Name);
                throw new InvalidOperationException($"Circular service dependency: {string.Join(" -> ", path)}.");
            }

            registration.IsCreating = true;
            _resolutionPath.Add(type);
            try {
                var instance = (T)registration.Create(this);
                if (instance == null) {
                    throw new InvalidOperationException($"The service factory for '{type.FullName}' returned null.");
                }

                registration.Instance = instance;
                Track(instance);
                return instance;
            }
            finally {
                _resolutionPath.RemoveAt(_resolutionPath.Count - 1);
                registration.IsCreating = false;
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            if (_resolutionPath.Count > 0) {
                throw new InvalidOperationException("A service cannot dispose its container during resolution.");
            }

            _disposed = true;
            _registrations.Clear();

            List<Exception> errors = null;
            for (var i = _owned.Count - 1; i >= 0; i--) {
                try {
                    _owned[i].Dispose();
                }
                catch (Exception exception) {
                    (errors ??= new List<Exception>()).Add(exception);
                }
            }

            _owned.Clear();
            if (errors != null) {
                throw new AggregateException("Service disposal failed.", errors);
            }
        }

        /// <summary>
        /// 登録フェーズでサービスを追加する
        /// </summary>
        private void Add(Type type, Registration registration) {
            ThrowIfDisposed();
            if (_sealed) {
                throw new InvalidOperationException("Service registration is already complete.");
            }

            if (!_registrations.TryAdd(type, registration)) {
                throw new InvalidOperationException($"Service '{type.FullName}' is already registered.");
            }
        }

        /// <summary>
        /// 同じインスタンスを一度だけ破棄対象に追加する
        /// </summary>
        private void Track(object instance) {
            if (instance is IDisposable disposable && !_owned.Exists(owned => ReferenceEquals(owned, disposable))) {
                _owned.Add(disposable);
            }
        }

        /// <summary>
        /// 破棄済みのコンテナへのアクセスを拒否する
        /// </summary>
        private void ThrowIfDisposed() {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(ServiceContainer));
            }
        }
    }
}
#endif