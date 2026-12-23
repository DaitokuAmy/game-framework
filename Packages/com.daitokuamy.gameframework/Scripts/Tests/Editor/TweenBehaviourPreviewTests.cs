using GameFramework.Editor.TweenSystem;
using GameFramework.TweenSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GameFramework.Tests.Editor {
    /// <summary>
    /// TweenBehaviourのプレビュー復元を検証
    /// </summary>
    public sealed class TweenBehaviourPreviewTests {
        [Test]
        public void ScalePreview_ShouldRestoreAnExternalTarget() {
            var host = new GameObject("Tween Host");
            var target = new GameObject("Tween Target");
            var behaviour = host.AddComponent<ScaleTweenBehaviour>();
            using var settings = new SerializedObject(behaviour);
            settings.FindProperty("_target").objectReferenceValue = target.transform;
            settings.ApplyModifiedPropertiesWithoutUndo();
            target.transform.localScale = Vector3.one * 2.0f;

            AnimationMode.StartAnimationMode();
            try {
                behaviour.RegisterEditorPreviewProperties(new TweenPreviewPropertyRegistry());
                behaviour.BeginEditorPreview(0.0);
                behaviour.TickEditorPreview(0.5f);

                Assert.That(target.transform.localScale.x, Is.EqualTo(2.1f).Within(0.0001f));
                Assert.That(host.transform.localScale, Is.EqualTo(Vector3.one));

                behaviour.EndEditorPreview();
                AnimationMode.StopAnimationMode();
                Assert.That(target.transform.localScale, Is.EqualTo(Vector3.one * 2.0f));
            } finally {
                behaviour.EndEditorPreview();
                AnimationMode.StopAnimationMode();
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(target);
            }
        }
    }
}
