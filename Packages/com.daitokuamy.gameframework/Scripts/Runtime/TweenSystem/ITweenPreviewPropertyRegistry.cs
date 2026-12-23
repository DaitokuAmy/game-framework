#if UNITY_EDITOR
using System;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// TweenのEditor Previewで変更するプロパティの登録先
    /// </summary>
    public interface ITweenPreviewPropertyRegistry {
        /// <summary>
        /// Previewで変更するプロパティを登録する
        /// </summary>
        /// <param name="target">変更対象</param>
        /// <param name="componentType">Animation Bindingに使用する型</param>
        /// <param name="propertyPath">SerializedPropertyのパス</param>
        void Register(UnityEngine.Object target, Type componentType, string propertyPath);
    }
}
#endif
