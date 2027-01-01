using System.Collections;
using UnityEngine.SceneManagement;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// 加算Scene付きSessionNode基底
    /// </summary>
    public abstract class AdditiveSceneSessionNode : SceneSessionNodeBase {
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
        protected override IEnumerator LoadSceneRoutine() => LoadSceneRoutine(ScenePath, LoadSceneMode.Additive);

        /// <inheritdoc/>
        protected override void UnloadScene(NavigationEngine engine, Scene scene) => engine.TrackSceneOperation(SceneManager.UnloadSceneAsync(scene));
    }
}
