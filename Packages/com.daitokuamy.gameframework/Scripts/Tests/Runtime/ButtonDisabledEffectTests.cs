using System.Collections;
using System.Reflection;
using GameFramework.UISystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GameFramework.Tests {
    /// <summary>ボタンの操作可否と演出の連携を検証する</summary>
    public sealed class ButtonDisabledEffectTests {
        /// <summary>操作不可時と非アクティブ化時に押下を解除し、Z スケールを保持することを検証する</summary>
        [Test]
        public void TouchAnimation_ReleasesPressAndPreservesDepthScale() {
            var target = new GameObject("Button", typeof(RectTransform), typeof(Button));
            try {
                var button = target.GetComponent<Button>();
                var animation = target.AddComponent<ScaleTouchAnimation>();
                typeof(TouchAnimation).GetField("_interactableTarget", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(animation, button);
                animation.UpdateType = UpdateType.Manual;
                target.transform.localScale = new Vector3(1.0f, 1.0f, 2.0f);
                var pointer = (IPointerDownHandler)animation;

                pointer.OnPointerDown(null);
                animation.ManualUpdate(1.0f);
                Assert.That(target.transform.localScale, Is.EqualTo(new Vector3(0.9f, 0.9f, 2.0f)));

                button.interactable = false;
                animation.ManualUpdate(1.0f);
                Assert.That(target.transform.localScale, Is.EqualTo(new Vector3(1.0f, 1.0f, 2.0f)));

                pointer.OnPointerDown(null);
                button.interactable = true;
                animation.ManualUpdate(1.0f);
                Assert.That(target.transform.localScale, Is.EqualTo(new Vector3(1.0f, 1.0f, 2.0f)));

                pointer.OnPointerDown(null);
                animation.ManualUpdate(1.0f);
                target.SetActive(false);
                Assert.That(target.transform.localScale, Is.EqualTo(new Vector3(1.0f, 1.0f, 2.0f)));
            }
            finally {
                Object.Destroy(target);
            }
        }

        /// <summary>有効化、親 CanvasGroup の変更、演出の解除を検証する</summary>
        [UnityTest]
        public IEnumerator Controller_ReflectsButtonAndCanvasGroupState() {
            var parent = new GameObject("Canvas group", typeof(CanvasGroup));
            try {
                var target = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
                target.SetActive(false);
                target.transform.SetParent(parent.transform, false);

                var group = parent.GetComponent<CanvasGroup>();
                var image = target.GetComponent<Image>();
                image.color = Color.red;

                var button = target.GetComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.interactable = false;

                var effect = target.AddComponent<ColorTintButtonDisabledEffect>();
                typeof(ColorTintButtonDisabledEffect).GetField("_graphics", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(effect, new Graphic[] { image });
                var controller = target.AddComponent<ButtonDisabledEffectController>();
                target.SetActive(true);
                Assert.That(image.color, Is.EqualTo(Color.gray));

                button.interactable = true;
                yield return null;
                yield return null;
                Assert.That(image.color, Is.EqualTo(Color.red));

                group.interactable = false;
                yield return null;
                yield return null;
                Assert.That(image.color, Is.EqualTo(Color.gray));

                controller.enabled = false;
                Assert.That(image.color, Is.EqualTo(Color.red));
            }
            finally {
                Object.Destroy(parent);
            }
        }
    }
}
