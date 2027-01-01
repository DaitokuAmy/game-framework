#if UNITY_EDITOR
using System;
using System.Collections;
using GameFramework.VfxSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameFramework.Tests {
    /// <summary>
    /// AutoPooledParticleSystem の実際の描画カメラを使った貸出と返却を検証する
    /// </summary>
    public sealed class AutoPooledParticleSystemTests {
        private GameObject _source;
        private GameObject _secondSource;
        private GameObject _thirdSource;
        private GameObject _manager;
        private GameObject _firstCamera;
        private GameObject _secondCamera;
        private RenderTexture _firstTarget;
        private RenderTexture _secondTarget;
        private string _prefabPath;

        /// <summary>
        /// 作業用の ParticleSystem Prefab と手動再生の Player を用意する
        /// </summary>
        [SetUp]
        public void SetUp() {
            _prefabPath = AssetDatabase.GenerateUniqueAssetPath("Assets/VfxPlayerTest.prefab");
            var template = new GameObject("World Particle Test");
            var particleSystem = template.AddComponent<ParticleSystem>();
            var main = particleSystem.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.simulationSpeed = 0.5f;
            main.startSpeed = 0.0f;
            main.startLifetime = 10.0f;
            var emission = particleSystem.emission;
            emission.enabled = false;
            var shape = particleSystem.shape;
            shape.enabled = false;
            var prefab = PrefabUtility.SaveAsPrefabAsset(template, _prefabPath);
            Object.DestroyImmediate(template);

            _source = new GameObject("Particle Player Test");
            _source.SetActive(false);
            var player = _source.AddComponent<AutoPooledParticleSystem>();
            using var serialized = new SerializedObject(player);
            serialized.FindProperty("_prefab").objectReferenceValue = prefab.GetComponent<ParticleSystem>();
            serialized.FindProperty("_playOnEnable").boolValue = false;
            serialized.FindProperty("_releaseDelay").floatValue = 0.1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// 作業用のアセットとシーンオブジェクトを解放する
        /// </summary>
        [TearDown]
        public void TearDown() {
            if (_secondCamera != null) {
                ParticleSystemPlayback.SetCameraExcludedFromCulling(_secondCamera.GetComponent<Camera>(), false);
            }

            Object.DestroyImmediate(_source);
            Object.DestroyImmediate(_secondSource);
            Object.DestroyImmediate(_thirdSource);
            Object.DestroyImmediate(_manager);
            Object.DestroyImmediate(_firstCamera);
            Object.DestroyImmediate(_secondCamera);
            Object.DestroyImmediate(_firstTarget);
            Object.DestroyImmediate(_secondTarget);
            if (!string.IsNullOrEmpty(_prefabPath)) {
                AssetDatabase.DeleteAsset(_prefabPath);
            }
        }

        /// <summary>
        /// 自動検出した複数カメラのマスクと除外、World Space 粒子の維持、再利用を検証する
        /// </summary>
        [UnityTest]
        public IEnumerator MultipleGameCameras_KeepWorldParticlesAndReuseInstance() {
            var player = _source.GetComponent<AutoPooledParticleSystem>();
            var first = CreateCamera("First Particle Camera", -100.0f, out _firstTarget);
            var second = CreateCamera("Second Particle Camera", 0.0f, out _secondTarget);
            _firstCamera = first.gameObject;
            _secondCamera = second.gameObject;
            var secondMask = second.cullingMask;
            second.cullingMask = 0;
            _source.SetActive(true);
            Assert.That(GameObject.Find("ParticleSystemPoolManager"), Is.Null);
            player.Play();
            _manager = GameObject.Find("ParticleSystemPoolManager");
            var manager = _manager.transform;
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(manager.childCount, Is.Zero, "A camera with a mismatched culling mask must not rent the effect.");

            second.cullingMask = secondMask;
            ParticleSystemPlayback.SetCameraExcludedFromCulling(second, true);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(manager.childCount, Is.Zero, "An explicitly excluded camera must not rent the effect.");

            ParticleSystemPlayback.SetCameraExcludedFromCulling(second, false);
            yield return WaitUntil(() => manager.childCount == 1 && manager.GetChild(0).gameObject.activeInHierarchy,
                "The second camera should rent the effect.");

            var defaultPool = manager.GetChild(0);
            var instance = defaultPool.GetChild(0).GetComponent<ParticleSystem>();
            player.PlaybackSpeed = 2.0f;
            Assert.That(instance.main.simulationSpeed, Is.EqualTo(1.0f).Within(0.001f));
            instance.Emit(1);
            yield return null;
            _source.transform.position = new Vector3(100.0f, 0.0f, 0.0f);
            yield return new WaitForSecondsRealtime(0.25f);

            Assert.That(instance.transform.position, Is.EqualTo(_source.transform.position));
            Assert.That(instance.gameObject.activeInHierarchy, Is.True,
                "A particle left in the second camera must keep its instance.");
            var particles = new ParticleSystem.Particle[1];
            Assert.That(instance.GetParticles(particles), Is.EqualTo(1));
            Assert.That(particles[0].position.x, Is.EqualTo(0.0f).Within(1.0f));

            second.transform.position += Vector3.left * 100.0f;
            yield return WaitUntil(() => !instance.gameObject.activeInHierarchy,
                "Leaving both frusta should return the effect.");
            _source.transform.position = new Vector3(-100.0f, 0.0f, 0.0f);
            yield return WaitUntil(() => instance.gameObject.activeInHierarchy,
                "The first camera should rent the same effect.");
            Assert.That(instance.transform.parent, Is.SameAs(defaultPool));
            Assert.That(defaultPool.childCount, Is.EqualTo(1));

            _source.SetActive(false);
            Assert.That(instance.gameObject.activeInHierarchy, Is.False);
        }

        /// <summary>
        /// 画面外で自動再生を要求し、速度変更までの経過時間を復帰時に適用する
        /// </summary>
        [UnityTest]
        public IEnumerator PlayOnEnable_CatchUpPreservesElapsedTimeAcrossSpeedChanges() {
            var player = _source.GetComponent<AutoPooledParticleSystem>();
            using (var serialized = new SerializedObject(player)) {
                serialized.FindProperty("_playOnEnable").boolValue = true;
                serialized.FindProperty("_resumeMode").enumValueIndex = (int)AutoPooledParticleSystem.ResumeMode.CatchUp;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var first = CreateCamera("First Particle Camera", -100.0f, out _firstTarget);
            _firstCamera = first.gameObject;
            _source.SetActive(true);
            _manager = GameObject.Find("ParticleSystemPoolManager");
            yield return new WaitForSeconds(0.3f);
            Assert.That(_manager.transform.childCount, Is.Zero);

            player.PlaybackSpeed = 0.0f;
            first.transform.position = new Vector3(0.0f, 0.0f, -10.0f);
            yield return WaitUntil(() => _manager.transform.childCount == 1, "Auto-play should rent on entering view.");
            var instance = _manager.transform.GetChild(0).GetChild(0).GetComponent<ParticleSystem>();
            Assert.That(instance.gameObject.activeSelf, Is.True);
            Assert.That(instance.time, Is.GreaterThan(0.08f));
            Assert.That(instance.main.simulationSpeed, Is.Zero);
        }

        /// <summary>
        /// オフセットによる貸出と Prefab ごとの計測範囲の再利用を検証する
        /// </summary>
        [UnityTest]
        public IEnumerator CenterOffset_EnablesFirstRentAndMeasuredBoundsAreSharedByPrefab() {
            var player = _source.GetComponent<AutoPooledParticleSystem>();
            var fallback = ParticleSystemPlayback.GetCullingBounds(player.Prefab);
            Assert.That(fallback.center, Is.EqualTo(Vector3.zero));
            Assert.That(fallback.size, Is.EqualTo(Vector3.one * 2.0f));

            var camera = CreateCamera("Offset Particle Camera", 10.0f, out _firstTarget);
            _firstCamera = camera.gameObject;
            _source.SetActive(true);
            player.Play();
            _manager = GameObject.Find("ParticleSystemPoolManager");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(_manager.transform.childCount, Is.Zero);

            player.CullingCenterOffset = new Vector3(10.0f, 0.0f, 0.0f);
            yield return WaitUntil(() => _manager.transform.childCount == 1,
                "The local offset should bring the first rental sphere into view.");
            Assert.That(ParticleSystemPlayback.GetCullingBounds(player.Prefab), Is.EqualTo(fallback));
            var instance = _manager.transform.GetChild(0).GetChild(0).GetComponent<ParticleSystem>();
            instance.Emit(new ParticleSystem.EmitParams { position = new Vector3(12.0f, 0.0f, 0.0f) }, 1);
            yield return WaitUntil(() => ParticleSystemPlayback.GetCullingBounds(player.Prefab).max.x >= 12.0f,
                "The visible particle should expand the shared prefab bounds.");

            var measuredBounds = ParticleSystemPlayback.GetCullingBounds(player.Prefab);
            _source.transform.position = new Vector3(200.0f, 0.0f, 0.0f);
            yield return null;
            yield return null;
            instance.Emit(new ParticleSystem.EmitParams { position = new Vector3(250.0f, 0.0f, 0.0f) }, 1);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(ParticleSystemPlayback.GetCullingBounds(player.Prefab), Is.EqualTo(measuredBounds),
                "The trajectory of a moving instance should not expand the shared prefab bounds.");

            _source.SetActive(false);
            _secondSource = Object.Instantiate(_source, Vector3.zero, Quaternion.identity);
            var second = _secondSource.GetComponent<AutoPooledParticleSystem>();
            second.CullingCenterOffset = Vector3.zero;
            _secondSource.SetActive(true);
            second.Play();
            yield return WaitUntil(() => instance.gameObject.activeSelf,
                "A placement without an offset should rent using the measured bounds from the same prefab.");
            Assert.That(_manager.transform.childCount, Is.EqualTo(1));
        }

        /// <summary>
        /// タグごとの貸出と、タグ指定・全件削除時の返却済みおよび貸出中の扱いを検証する
        /// </summary>
        [UnityTest]
        public IEnumerator PoolTags_IsolateInstancesAndDiscardClearedRentalsOnReturn() {
            _firstCamera = CreateCamera("Tagged Particle Camera", 0.0f, out _firstTarget).gameObject;
            _secondSource = Object.Instantiate(_source);
            _thirdSource = Object.Instantiate(_source);
            var battle = _source.GetComponent<AutoPooledParticleSystem>();
            var common = _secondSource.GetComponent<AutoPooledParticleSystem>();
            var defaultPlayer = _thirdSource.GetComponent<AutoPooledParticleSystem>();
            battle.PoolTag = "Battle";
            common.PoolTag = "Common";
            defaultPlayer.PoolTag = " ";
            Assert.That(defaultPlayer.PoolTag, Is.Empty);

            _source.SetActive(true);
            _secondSource.SetActive(true);
            _thirdSource.SetActive(true);
            battle.Play();
            common.Play();
            defaultPlayer.Play();
            _manager = GameObject.Find("ParticleSystemPoolManager");
            var manager = _manager.transform;
            yield return WaitUntil(() => manager.childCount == 3, "Each tag should rent from a separate Pool Root.");

            var battleRoot = manager.Find("Pool: Battle");
            var commonRoot = manager.Find("Pool: Common");
            var defaultRoot = manager.Find("Default Pool");
            var battleInstance = battleRoot.GetChild(0).GetComponent<ParticleSystem>();
            var commonInstance = commonRoot.GetChild(0).GetComponent<ParticleSystem>();
            var defaultInstance = defaultRoot.GetChild(0).GetComponent<ParticleSystem>();
            battleInstance.Emit(1);
            defaultInstance.Emit(1);

            common.Stop();
            Assert.That(commonInstance.gameObject.activeSelf, Is.False);
            ParticleSystemPlayback.ClearCache("Battle");
            yield return null;
            Assert.That(battleInstance != null && battleInstance.gameObject.activeSelf, Is.True);
            Assert.That(commonInstance != null && !commonInstance.gameObject.activeSelf, Is.True);
            Assert.That(defaultInstance != null && defaultInstance.gameObject.activeSelf, Is.True);

            battle.Stop();
            yield return WaitUntil(() => battleRoot == null, "The cleared Pool Root should disappear on the last return.");
            battle.Play();
            yield return WaitUntil(() => manager.Find("Pool: Battle") != null, "Renting again should create a new Pool Root.");
            var replacementRoot = manager.Find("Pool: Battle");
            var replacement = replacementRoot.GetChild(0).GetComponent<ParticleSystem>();
            replacement.Emit(1);

            ParticleSystemPlayback.ClearAllCaches();
            yield return WaitUntil(() => commonRoot == null, "ClearAllCaches should destroy inactive instances.");
            Assert.That(defaultInstance != null && defaultInstance.gameObject.activeSelf, Is.True);
            Assert.That(replacement != null && replacement.gameObject.activeSelf, Is.True);
            defaultPlayer.Stop();
            battle.Stop();
            yield return WaitUntil(() => manager.childCount == 0, "All cleared Pool Roots should disappear after return.");
        }

        /// <summary>
        /// 別々の描画カメラを用意する
        /// </summary>
        /// <param name="name">カメラ名</param>
        /// <param name="x">ワールド X 座標</param>
        /// <param name="target">描画先</param>
        private Camera CreateCamera(string name, float x, out RenderTexture target) {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.transform.position = new Vector3(x, 0.0f, -10.0f);
            camera.orthographic = true;
            camera.orthographicSize = 4.0f;
            target = new RenderTexture(64, 64, 16);
            camera.targetTexture = target;
            return camera;
        }

        /// <summary>
        /// 描画で可視状態が更新されるまで待機する
        /// </summary>
        /// <param name="predicate">終了条件</param>
        /// <param name="message">失敗時の説明</param>
        private IEnumerator WaitUntil(Func<bool> predicate, string message) {
            var deadline = Time.realtimeSinceStartup + 3.0f;
            while (!predicate() && Time.realtimeSinceStartup < deadline) {
                yield return null;
            }

            Assert.That(predicate(), Is.True, message);
        }
    }
}
#endif
