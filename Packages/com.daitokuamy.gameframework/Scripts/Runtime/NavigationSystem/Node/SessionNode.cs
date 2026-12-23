using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if USE_VCONTAINER
using VContainer;
#else
using System;
#endif

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// 最上位または別の Session の配下に置ける NavNode
    /// </summary>
    public abstract class SessionNode : NavNode, ISessionNode {
        private readonly List<ServiceInstaller> _installers = new();
        private DisposableScope _preparationScope;
        private GameObject _installerRoot;
        private bool _prepared;

        /// <inheritdoc/>
        protected override bool IsParallelLoading => false;

        /// <summary>
        /// サービス登録に使う Prefab アセットを準備する
        /// </summary>
        /// <param name="builder">Session が生成する Prefab の登録先</param>
        /// <param name="scope">アセット参照を保持するスコープ</param>
        protected virtual IEnumerator RegisterInstallerPrefabsRoutine(InstallerPrefabBuilder builder, IScope scope) {
            yield break;
        }

#if USE_VCONTAINER
        /// <summary>
        /// VContainer に Session のサービスを登録する
        /// </summary>
        /// <param name="builder">Session が所有する VContainer の登録先</param>
        protected virtual void Configure(IContainerBuilder builder) { }
#else
        /// <summary>
        /// 標準または独自のコンテナに Session のサービスを登録する
        /// </summary>
        /// <param name="registry">Session が所有するコンテナの登録先</param>
        protected virtual void Configure(IServiceRegistry registry) { }
#endif

        /// <summary>
        /// Installer を収集するシーンを非同期で準備する
        /// </summary>
        protected virtual IEnumerator PrepareSceneRoutine() { yield break; }

        /// <summary>
        /// Installer の収集と Prefab の配置に使用するシーンを取得する
        /// </summary>
        protected virtual Scene GetInstallerScene() => default;

        /// <summary>
        /// 準備したシーンの解放を開始する
        /// </summary>
        protected virtual void ReleaseScene() { }

        /// <summary>
        /// シーンを準備し、シーンと生成した Prefab から Installer を収集する
        /// </summary>
        /// <param name="engine">シーン操作と遷移を管理するエンジン</param>
        internal IEnumerator PrepareRoutine(NavigationEngine engine) {
            if (_prepared) {
                yield break;
            }

            AttachEngine(engine);
            _preparationScope = new DisposableScope();
            var prefabs = new InstallerPrefabBuilder();
            yield return RegisterInstallerPrefabsRoutine(prefabs, _preparationScope);
            yield return PrepareSceneRoutine();

            var scene = GetInstallerScene();
            if (scene.IsValid()) {
                foreach (var root in scene.GetRootGameObjects()) {
                    _installers.AddRange(root.GetComponentsInChildren<ServiceInstaller>(true));
                }
            }

            if (prefabs.Prefabs.Count != 0) {
                _installerRoot = new GameObject("Service Installers");
                _installerRoot.SetActive(false);
                if (scene.IsValid()) {
                    SceneManager.MoveGameObjectToScene(_installerRoot, scene);
                }
                else {
                    UnityEngine.Object.DontDestroyOnLoad(_installerRoot);
                }

                foreach (var prefab in prefabs.Prefabs) {
                    var instance = UnityEngine.Object.Instantiate(prefab, _installerRoot.transform, false);
                    _installers.AddRange(instance.GetComponentsInChildren<ServiceInstaller>(true));
                }
            }

            _prepared = true;
        }

        /// <inheritdoc/>
        private protected override void OnServicesReady() {
            var listeners = new List<IServiceInjected>();
            foreach (var installer in _installers) {
                foreach (var component in installer.GetComponentsInChildren<MonoBehaviour>(true)) {
                    if (component is IServiceInjected listener && !listeners.Contains(listener)) {
                        listeners.Add(listener);
#if USE_VCONTAINER
                        Resolver.Inject(listener);
#endif
                    }
                }
            }

            foreach (var listener in listeners) {
                listener.OnServiceInjected();
            }
        }

        /// <inheritdoc/>
        private protected override void SetPreparedObjectsActive(bool active) {
            if (_installerRoot != null) {
                _installerRoot.SetActive(active);
            }
        }

        /// <inheritdoc/>
        private protected override void ReleasePreparation() {
            _prepared = false;
            _installers.Clear();
            if (_installerRoot != null) {
                _installerRoot.SetActive(false);
                UnityEngine.Object.Destroy(_installerRoot);
                _installerRoot = null;
            }

            var scope = _preparationScope;
            _preparationScope = null;
            using (scope) {
                ReleaseScene();
            }
        }

#if USE_VCONTAINER
        /// <inheritdoc/>
        private protected sealed override IObjectResolver CreateOwnedObjectResolver(IObjectResolver parentResolver) {
            if (parentResolver != null) {
                return parentResolver.CreateScope(ConfigureAndInstall);
            }

            var builder = new ContainerBuilder();
            ConfigureAndInstall(builder);
            return builder.Build();
        }

        /// <summary>
        /// Session と各 Installer の登録を同じコンテナに追加する
        /// </summary>
        /// <param name="builder">Session の登録先</param>
        private void ConfigureAndInstall(IContainerBuilder builder) {
            Configure(builder);
            foreach (var installer in _installers) {
                installer.Install(builder);
            }
        }
#else
        /// <inheritdoc/>
        private protected sealed override (IServiceResolver Resolver, IDisposable Owner) CreateOwnedServices(IServiceResolver parentResolver) {
            var createContainer = Engine.SessionContainerFactory;
            if (createContainer != null) {
                var scope = createContainer(parentResolver, ConfigureAndInstall);
                if (scope.Resolver == null || scope.Owner == null) {
                    scope.Owner?.Dispose();
                    throw new InvalidOperationException("The session container factory must return a resolver and an owner.");
                }

                return scope;
            }

            var container = new ServiceContainer(parentResolver);
            try {
                ConfigureAndInstall(container);
                container.Seal();
                return (container, container);
            }
            catch {
                container.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Session と各 Installer の登録を同じコンテナに追加する
        /// </summary>
        /// <param name="registry">Session の登録先</param>
        private void ConfigureAndInstall(IServiceRegistry registry) {
            Configure(registry);
            foreach (var installer in _installers) {
                installer.Install(registry);
            }
        }
#endif
    }
}
