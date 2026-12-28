using UnityEditor;

namespace GameFramework.ActorSystem.Editor {
    /// <summary>
    /// メッシュスロットのInspectorから素体のプレビューを開く
    /// </summary>
    [CustomEditor(typeof(MeshAvatarSlot))]
    internal sealed class MeshAvatarSlotEditor : UnityEditor.Editor {
        /// <inheritdoc/>
        public override void OnInspectorGUI() {
            DrawDefaultInspector();
            if (UnityEngine.GUILayout.Button("Preview Avatar")) {
                AvatarSlotPreviewWindow.Open((MeshAvatarSlot)target);
            }
        }
    }
}
