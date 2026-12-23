using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// コンテナ構築前にシーンを準備する Session の基底
    /// </summary>
    public abstract class SceneSessionNodeBase : SessionNode {
        private AsyncOperation _sceneLoad;

        /// <summary>この Session が取得したシーン</summary>
        protected Scene LoadedScene { get; private set; }

        /// <summary>
        /// コンテナ構築前にシーンを読み込む
        /// </summary>
        protected abstract IEnumerator LoadSceneRoutine();

        /// <summary>
        /// Session が取得したシーンを解放する
        /// </summary>
        /// <param name="engine">解放時のシーン操作を追跡するエンジン</param>
        /// <param name="scene">この Session が読み込んだシーン</param>
        protected abstract void UnloadScene(NavigationEngine engine, Scene scene);

        /// <summary>
        /// シーン読み込みを追跡し、ロードされた実体を保持する
        /// </summary>
        /// <param name="path">読み込むシーンのパスまたは名前</param>
        /// <param name="mode">シーンのロードモード</param>
        protected IEnumerator LoadSceneRoutine(string path, LoadSceneMode mode) {
            var existingScenes = new System.Collections.Generic.HashSet<Scene>();
            for (var i = 0; i < SceneManager.sceneCount; i++) {
                existingScenes.Add(SceneManager.GetSceneAt(i));
            }

            var operation = SceneManager.LoadSceneAsync(path, mode);
            if (operation == null) {
                throw new InvalidOperationException($"Scene '{path}' could not be loaded.");
            }

            var engine = Engine;
            var completed = false;
            _sceneLoad = engine.TrackSceneOperation(operation);
            operation.completed += _ => {
                for (var i = 0; i < SceneManager.sceneCount; i++) {
                    var scene = SceneManager.GetSceneAt(i);
                    if (!existingScenes.Contains(scene) && (scene.path == path || scene.name == path)) {
                        if (_sceneLoad == operation) {
                            LoadedScene = scene;
                        }
                        else {
                            // 遷移のキャンセル後にロードが完了したシーンを回収する
                            UnloadScene(engine, scene);
                        }
                        break;
                    }
                }
                completed = true;
            };
            yield return operation;
            // AsyncOperation の完了通知が実行されるまで待つ
            while (!completed) {
                yield return null;
            }

            if (!LoadedScene.IsValid()) {
                throw new InvalidOperationException($"Loaded scene '{path}' was not found.");
            }
        }

        /// <inheritdoc/>
        protected sealed override IEnumerator PrepareSceneRoutine() => LoadSceneRoutine();

        /// <inheritdoc/>
        protected sealed override void ReleaseScene() {
            _sceneLoad = null;
            var scene = LoadedScene;
            LoadedScene = default;
            if (scene.isLoaded) {
                UnloadScene(Engine, scene);
            }
        }

        /// <inheritdoc/>
        protected sealed override Scene GetInstallerScene() => LoadedScene;
    }
}
