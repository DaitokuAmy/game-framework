using GameFramework.UISystem;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameFramework.Tests {
    /// <summary>
    /// UISystem の回帰テスト
    /// </summary>
    public class UISystemTests {
        /// <summary>
        /// Handler 解除時に OnUnregistered が呼ばれることを検証
        /// </summary>
        [Test]
        public void UnregisterHandler_ShouldInvokeOnUnregistered() {
            var root = CreateUiGameObject("ScreenRoot");
            try {
                var screen = root.AddComponent<UIScreen>();

                var handler = new TrackingHandler();
                screen.RegisterHandler(handler);
                screen.UnregisterHandler(handler);

                Assert.That(handler.RegisteredCount, Is.EqualTo(1));
                Assert.That(handler.UnregisteredCount, Is.EqualTo(1));
            }
            finally {
                DestroyImmediateIfExists(root);
            }
        }

        /// <summary>
        /// Skip でも完了通知が飛ぶことを検証
        /// </summary>
        [Test]
        public void Skip_ShouldInvokeFinishedEvent() {
            var player = new UIAnimationPlayer();
            try {
                var animation = new TestAnimation(0.5f);
                var handle = player.Play(animation);
                var finished = false;
                handle.FinishedEvent += () => finished = true;

                handle.Skip();

                Assert.That(finished, Is.True);
                Assert.That(handle.IsFinished, Is.True);
            }
            finally {
                player.Dispose();
            }
        }

        /// <summary>
        /// テスト用 Handler
        /// </summary>
        private sealed class TrackingHandler : IUIScreenHandler {
            public int RegisteredCount { get; private set; }
            public int UnregisteredCount { get; private set; }

            public bool IsActive { get; private set; }

            public void OnRegistered(UIScreen screen) {
                RegisteredCount++;
            }

            public void OnUnregistered() {
                UnregisteredCount++;
            }

            public void PreOpen() {
            }

            public void PostOpen() {
            }

            public void Activate() {
                IsActive = true;
            }

            public void Update(float deltaTime) {
            }

            public void LateUpdate(float deltaTime) {
            }

            public void Deactivate() {
                IsActive = false;
            }

            public void PreClose() {
            }

            public void PostClose() {
            }
        }

        /// <summary>
        /// テスト用 UIAnimation
        /// </summary>
        private sealed class TestAnimation : IUIAnimation {
            public float Duration { get; }

            public TestAnimation(float duration) {
                Duration = duration;
            }

            public void SetTime(float time) {
            }

            public void OnPlay() {
            }
        }

        /// <summary>
        /// Screen の登録に使用する UI ルートを生成する
        /// </summary>
        private static GameObject CreateUiGameObject(string name) => new(name, typeof(RectTransform), typeof(CanvasGroup));

        /// <summary>
        /// 生成済みオブジェクトを解放する
        /// </summary>
        private static void DestroyImmediateIfExists(GameObject target) {
            if (target != null) {
                Object.DestroyImmediate(target);
            }
        }
    }
}
