using System.Collections;
using UnityEngine.SceneManagement;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// シーン切り替えSessionNode基底
    /// </summary>
    public abstract class SceneSessionNode : SceneSessionNodeBase {
        /// <summary>読み込み前の空シーンPath</summary>
        protected virtual string EmptyScenePath => "empty";
        /// <summary>読み込むシーンPath</summary>
        protected abstract string ScenePath { get; }

        /// <inheritdoc/>
        protected override ITransition OverrideTransition(INavNode nextNode, ITransition transition) {
            if (transition is not OutInTransition) {
                return new OutInTransition();
            }

            return transition;
        }

        /// <inheritdoc/>
        protected override IEnumerator LoadSceneRoutine() {
            var activeScene = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(EmptyScenePath) && activeScene.path != EmptyScenePath && activeScene.name != EmptyScenePath) {
                yield return Engine.TrackSceneOperation(SceneManager.LoadSceneAsync(EmptyScenePath, LoadSceneMode.Single));
            }

            yield return LoadSceneRoutine(ScenePath, LoadSceneMode.Single);
        }

        /// <inheritdoc/>
        protected override void UnloadScene(NavigationEngine engine, Scene scene) {
            if (!string.IsNullOrEmpty(EmptyScenePath)) {
                engine.TrackSceneOperation(SceneManager.LoadSceneAsync(EmptyScenePath, LoadSceneMode.Single));
            }
        }
    }
}
