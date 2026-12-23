using System;
using System.Globalization;
using GameFramework.TweenSystem;
using UnityEditor;

namespace GameFramework.Editor.TweenSystem {
    /// <summary>
    /// AnimationModeへTweenのPreview対象プロパティを登録するクラス
    /// </summary>
    public sealed class TweenPreviewPropertyRegistry : ITweenPreviewPropertyRegistry {
        /// <inheritdoc/>
        public void Register(UnityEngine.Object target, Type componentType, string propertyPath) {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyPath);
            if (property == null) {
                throw new ArgumentException($"Property '{propertyPath}' was not found on {target.GetType().Name}.", nameof(propertyPath));
            }

            if (property.propertyType != SerializedPropertyType.Float) {
                throw new ArgumentException($"Property '{propertyPath}' must be a float property.", nameof(propertyPath));
            }

            var binding = EditorCurveBinding.FloatCurve(string.Empty, componentType, propertyPath);
            var modification = new PropertyModification {
                target = target,
                propertyPath = propertyPath,
                value = property.floatValue.ToString("R", CultureInfo.InvariantCulture),
            };

            AnimationMode.AddPropertyModification(binding, modification, true);
        }
    }
}
