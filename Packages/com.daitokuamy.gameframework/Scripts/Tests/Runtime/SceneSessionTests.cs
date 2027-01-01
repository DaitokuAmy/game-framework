using System;
using System.Collections;
using System.Threading;
using GameFramework.NavigationSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.Tests {
    /// <summary>
    /// シーンと Session のサービスの準備順を検証する
    /// </summary>
    public class SceneSessionTests {
        private const string ScenePath = "Assets/SampleGame/Scenes/empty.unity";

        /// <summary>遷移元となるルート Session</summary>
        public sealed class Root : SessionNode { }

        /// <summary>加算シーンから Installer を集める遷移先</summary>
        public sealed class Destination : AdditiveSceneSessionNode {
            /// <inheritdoc/>
            protected override string ScenePath => SceneSessionTests.ScenePath;
        }

        /// <summary>非同期で登録した Installer Prefab を加算シーンに生成する遷移先</summary>
        public sealed class PrefabDestination : AdditiveSceneSessionNode {
            /// <summary>Session の準備中に登録する Installer Prefab</summary>
            public GameObject InstallerTemplate { get; set; }

            /// <inheritdoc/>
            protected override string ScenePath => SceneSessionTests.ScenePath;

            /// <inheritdoc/>
            protected override IEnumerator RegisterInstallerPrefabsRoutine(InstallerPrefabBuilder builder, IScope scope) {
                yield return null;
                builder.AddPrefab(InstallerTemplate);
            }
        }

        /// <summary>シーン準備後のサービス登録に失敗する遷移先</summary>
        public sealed class FailingDestination : AdditiveSceneSessionNode {
            /// <inheritdoc/>
            protected override string ScenePath => SceneSessionTests.ScenePath;

#if USE_VCONTAINER
            /// <inheritdoc/>
            protected override void Configure(IContainerBuilder builder) => throw new InvalidOperationException("Registration failed");
#else
            /// <inheritdoc/>
            protected override void Configure(IServiceRegistry registry) => throw new InvalidOperationException("Registration failed");
#endif
        }

        /// <summary>ロード中に親 Session に登録された Installer を解決する画面</summary>
        public sealed class DestinationScreen : ScreenNode {
            /// <summary>ロード時に解決した Installer</summary>
            internal SceneSessionTestInstaller Installer { get; private set; }
            /// <summary>ロード時に Installer が有効だったか</summary>
            internal bool InstallerActiveDuringLoad { get; private set; }

            /// <inheritdoc/>
            protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
                Installer = Resolve<SceneSessionTestInstaller>();
                InstallerActiveDuringLoad = Installer.gameObject.activeInHierarchy;
                yield break;
            }
        }

        /// <summary>
        /// 加算シーンのサービスを子ノードのロード時に解決でき、戻るとシーンが解放されることを検証する
        /// </summary>
        [UnityTest]
        public IEnumerator AdditiveScene_InstallsBeforeChildLoadsAndUnloadsAfterBack() {
            using var engine = CreateEngine<Destination>();
            using (var early = engine.WarmUp(3, NavNodeWarmUpLevel.Loaded)) {
                Assert.That(early.Exception, Is.Not.Null);
            }

            yield return Complete(engine, engine.TransitionTo(1));
            SceneManager.sceneLoaded += AddInstaller;
            try {
                var handle = engine.TransitionTo(3);
                yield return Complete(engine, handle);
                Assert.That(handle.Exception, Is.Null);
                var installer = ((DestinationScreen)engine.GetCurrentNode()).Installer;
                Assert.That(installer.Notified, Is.True);
                Assert.That(installer.gameObject.scene.path, Is.EqualTo(ScenePath));
                var scene = installer.gameObject.scene;
                yield return Complete(engine, engine.TransitionTo(1));
                Assert.That(scene.isLoaded, Is.False);
            }
            finally {
                SceneManager.sceneLoaded -= AddInstaller;
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Installer Prefab が準備済みシーンに生成され、離脱時に生成物が破棄されることを検証する
        /// </summary>
        [UnityTest]
        public IEnumerator InstallerPrefab_UsesPreparedSceneAndIsDestroyedAfterBack() {
            using var engine = CreateEngine<PrefabDestination>();
            var source = new GameObject("Installer Template");
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/InstallerTemplate.prefab");
            try {
                source.AddComponent<SceneSessionTestInstaller>();
                var template = PrefabUtility.SaveAsPrefabAsset(source, path);
                Assert.That(engine.TryGetNode<PrefabDestination>(2, out var destination), Is.True);
                destination.InstallerTemplate = template;

                var handle = engine.TransitionTo(3);
                yield return Complete(engine, handle);
                Assert.That(handle.Exception, Is.Null);
                var screen = (DestinationScreen)engine.GetCurrentNode();
                var instance = screen.Installer;
                Assert.That(screen.InstallerActiveDuringLoad, Is.True);
                Assert.That(instance.gameObject, Is.Not.SameAs(template));
                Assert.That(instance.Notified, Is.True);
                Assert.That(instance.gameObject.scene.path, Is.EqualTo(ScenePath));

                yield return Complete(engine, engine.TransitionTo(1));
                yield return null;
                Assert.That(instance == null, Is.True);
                Assert.That(template != null, Is.True);
            }
            finally {
                UnityEngine.Object.Destroy(source);
                AssetDatabase.DeleteAsset(path);
            }
        }
#endif

        /// <summary>
        /// ロード中のキャンセルでシーンが解放され、遷移元の経路が復元されることを検証する
        /// </summary>
        [UnityTest]
        public IEnumerator CancellationDuringSceneLoad_UnloadsSceneAndRestoresPriorPath() {
            using var engine = CreateEngine<Destination>();
            using var cancellation = new CancellationTokenSource();
            yield return Complete(engine, engine.TransitionTo(1));
            Scene loaded = default;
            SceneManager.sceneLoaded += CancelOnLoad;
            try {
                var handle = engine.TransitionTo(3, ct: cancellation.Token);
                yield return Complete(engine, handle);
                Assert.That(handle.Exception, Is.TypeOf<OperationCanceledException>());
                Assert.That(engine.CurrentNodeId, Is.EqualTo(1));
                Assert.That(loaded.isLoaded, Is.False);
            }
            finally {
                SceneManager.sceneLoaded -= CancelOnLoad;
            }

            // ロード結果を保持し、遷移がシーンを引き取る前にキャンセルする
            void CancelOnLoad(Scene scene, LoadSceneMode mode) {
                if (scene.path == ScenePath) {
                    loaded = scene;
                    cancellation.Cancel();
                }
            }
        }

        /// <summary>
        /// サービス登録に失敗した場合もシーンが解放され、遷移元の経路が復元されることを検証する
        /// </summary>
        [UnityTest]
        public IEnumerator FailedConfigure_UnloadsPreparedSceneAndRestoresPriorPath() {
            using var engine = CreateEngine<FailingDestination>();
            yield return Complete(engine, engine.TransitionTo(1));
            var handle = engine.TransitionTo(3);
            yield return Complete(engine, handle);
            Assert.That(handle.Exception, Is.TypeOf<InvalidOperationException>());
            Assert.That(engine.CurrentNodeId, Is.EqualTo(1));
            Assert.That(SceneManager.GetSceneByPath(ScenePath).isLoaded, Is.False);
        }

        /// <summary>
        /// 遷移元のルートとテスト対象の Session を持つエンジンを作成する
        /// </summary>
        /// <typeparam name="TSession">検証する遷移先の Session 型</typeparam>
        private static NavigationEngine CreateEngine<TSession>() where TSession : SessionNode, new() => NavigationEngineBuilder.Create()
            .SetRoot<Root>(1, root => root.AddSession<TSession>(2, session => session.AddScreen<DestinationScreen>(3)))
            .Build();

        /// <summary>
        /// テスト対象の加算シーンに Installer を配置する
        /// </summary>
        /// <param name="scene">ロードされたシーン</param>
        /// <param name="mode">シーンのロードモード</param>
        private static void AddInstaller(Scene scene, LoadSceneMode mode) {
            if (scene.path == ScenePath) {
                var root = new GameObject("Test Installer");
                SceneManager.MoveGameObjectToScene(root, scene);
                root.AddComponent<SceneSessionTestInstaller>();
            }
        }

        /// <summary>
        /// 指定した遷移が完了するまでエンジンをフレームごとに進める
        /// </summary>
        /// <param name="engine">遷移を処理するエンジン</param>
        /// <param name="handle">完了を待機する遷移</param>
        private static IEnumerator Complete(NavigationEngine engine, TransitionHandle<INavNode> handle) {
            var deadline = Time.realtimeSinceStartupAsDouble + 10;
            while (!handle.IsDone && Time.realtimeSinceStartupAsDouble < deadline) {
                engine.Tick();
                yield return null;
            }

            Assert.That(handle.IsDone, Is.True);
        }
    }
}
