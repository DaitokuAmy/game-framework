using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GameFramework.ActorSystem.Editor {
    /// <summary>
    /// 専用のプレビューシーンに表示用の階層を生成する
    /// </summary>
    internal sealed class AvatarSlotPreviewWindow : EditorWindow {
        private const float DefaultYaw = -155f;

        [SerializeField]
        private MeshAvatarSlot _slot;
        private readonly Dictionary<MeshAvatarSlot, GameObject> _overrides = new();
        private PreviewRenderUtility _preview;
        private Bounds _bounds;
        private float _yaw = DefaultYaw;
        private float _pitch = 10f;
        private float _zoom = 1f;
        private Vector2 _pan;
        private string _message;
        private Animator _animator;
        private AnimationClip _clip;
        private AnimationClip _previewClip;
        private PlayableGraph _graph;
        private AnimationClipPlayable _clipPlayable;
        private double _lastUpdate;
        private double _time;
        private float _speed = 1f;
        private bool _playing;
        private bool _showSlots = true;
        private Vector2 _slotScroll;

        /// <summary>
        /// 指定されたスロットを含む素体を表示する
        /// </summary>
        /// <param name="slot">Inspectorで選択したスロット</param>
        internal static void Open(MeshAvatarSlot slot) {
            var window = GetWindow<AvatarSlotPreviewWindow>("Avatar Slot Preview");
            window.minSize = new Vector2(360f, 340f);
            window._overrides.Clear();
            window._slot = slot;
            window.Rebuild();
            window.Show();
        }

        /// <summary>
        /// 表示設定とプレビュー画像を描画する
        /// </summary>
        private void OnGUI() {
            if (_slot == null) {
                EditorGUILayout.HelpBox("Select a MeshAvatarSlot to preview its avatar.", MessageType.Info);
                return;
            }

            var refresh = false;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar)) {
                _showSlots = GUILayout.Toggle(_showSlots, Icon("Prefab Icon", "Slots", "Show or hide avatar slots"), EditorStyles.toolbarButton);
                GUILayout.FlexibleSpace();
                GUILayout.Label(_slot.transform.root.name, EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(_overrides.Count == 0)) {
                    if (ToolbarIcon("TreeEditor.Refresh", "Reset", "Restore all slot defaults")) {
                        _overrides.Clear();
                        refresh = true;
                    }
                }

                refresh |= ToolbarIcon("Refresh", "Reload", "Reload preview from Inspector settings");
                if (ToolbarIcon("ViewToolOrbit", "Frame", "Reset camera angle, pan and zoom")) {
                    _yaw = DefaultYaw;
                    _pitch = 10f;
                    _zoom = 1f;
                    _pan = Vector2.zero;
                }
            }

            if (_showSlots) {
                refresh |= DrawSlots();
            }

            if (refresh) {
                Rebuild();
            }

            if (!string.IsNullOrEmpty(_message)) {
                EditorGUILayout.HelpBox(_message, MessageType.Info);
            }

            if (_preview == null) {
                return;
            }

            var rect = GUILayoutUtility.GetRect(32f, 32f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            HandlePreviewInput(rect);
            DrawViewport(rect);
            DrawTransport();
        }

        /// <summary>
        /// キャラクターとマウス操作のガイドを表示する
        /// </summary>
        /// <param name="rect">プレビュー画像の表示領域</param>
        private void DrawViewport(Rect rect) {
            if (Event.current.type != EventType.Repaint || rect.width < 2 || rect.height < 2) {
                return;
            }

            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            var radius = Mathf.Max(0.01f, _bounds.extents.magnitude);
            var distance = radius * 3f / _zoom * Mathf.Max(1f, rect.height / rect.width);
            var camera = _preview.camera;
            var center = _bounds.center + rotation * new Vector3(_pan.x, _pan.y, 0f);
            camera.transform.SetPositionAndRotation(center - rotation * Vector3.forward * distance, rotation);
            camera.nearClipPlane = radius * 0.005f;
            camera.farClipPlane = distance + radius * 4f;
            _preview.BeginPreview(rect, GUIStyle.none);
            _preview.Render(true);
            GUI.DrawTexture(rect, _preview.EndPreview(), ScaleMode.StretchToFill, false);
            if (rect.width >= 320f) {
                GUI.Box(new Rect(rect.x + 8f, rect.yMax - 24f, 300f, 18f),
                    "LMB Orbit     RMB/MMB Pan     Scroll Zoom", EditorStyles.helpBox);
            }
        }

        /// <summary>
        /// シークバーとクリップの再生コントロールを表示する
        /// </summary>
        private void DrawTransport() {
            var ready = _previewClip != null && _graph.IsValid();
            if (ready) {
                using (new EditorGUILayout.HorizontalScope()) {
                    GUILayout.Label($"{_time:0.00} s", EditorStyles.miniLabel, GUILayout.Width(52f));
                    EditorGUI.BeginChangeCheck();
                    var time = GUILayout.HorizontalSlider((float)_time, 0f, _previewClip.length, GUILayout.ExpandWidth(true));
                    if (EditorGUI.EndChangeCheck()) {
                        _playing = false;
                        EvaluatePose(time);
                    }

                    GUILayout.Label($"{_previewClip.length:0.00} s", EditorStyles.miniLabel, GUILayout.Width(52f));
                }
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar)) {
                using (new EditorGUI.DisabledScope(!ready)) {
                    if (ToolbarIcon(_playing ? "PauseButton" : "PlayButton", _playing ? "Pause" : "Play", _playing ? "Pause playback" : "Play clip")) {
                        _playing = !_playing;
                        _lastUpdate = EditorApplication.timeSinceStartup;
                    }
                }

                var label = _clip != null ? _clip.name : "Drop an AnimationClip into the viewport";
                GUILayout.Label(new GUIContent(label, label), EditorStyles.miniLabel, GUILayout.ExpandWidth(true));
                GUILayout.FlexibleSpace();
                if (ready) {
                    GUILayout.Label("Speed", EditorStyles.miniLabel, GUILayout.Width(38f));
                    _speed = GUILayout.HorizontalSlider(_speed, 0.1f, 3f, GUILayout.Width(64f));
                    _speed = Mathf.Clamp(EditorGUILayout.FloatField(_speed, EditorStyles.toolbarTextField, GUILayout.Width(40f)), 0.1f, 3f);
                }

                if (_clip != null && GUILayout.Button(new GUIContent("Clear", "Clear clip and restore the bind pose"), EditorStyles.toolbarButton)) {
                    _clip = null;
                    Rebuild();
                }
            }
        }

        /// <summary>
        /// Unityアイコンを使ったツールバーのボタンを描画する
        /// </summary>
        /// <param name="iconName">Unity Editorのアイコン名</param>
        /// <param name="label">アイコンが利用できない場合のラベル</param>
        /// <param name="tooltip">操作の説明</param>
        private static bool ToolbarIcon(string iconName, string label, string tooltip) {
            return GUILayout.Button(Icon(iconName, label, tooltip), EditorStyles.toolbarButton, GUILayout.MinWidth(25f));
        }

        /// <summary>
        /// ツールチップ付きのアイコンを取得する
        /// </summary>
        /// <param name="iconName">Unity Editorのアイコン名</param>
        /// <param name="label">アイコンが利用できない場合のラベル</param>
        /// <param name="tooltip">操作の説明</param>
        private static GUIContent Icon(string iconName, string label, string tooltip) {
            var image = EditorGUIUtility.FindTexture(iconName);
            return image != null ? new GUIContent(image, tooltip) : new GUIContent(label, tooltip);
        }

        /// <summary>
        /// 閉じたときやスクリプトの再読み込み時に表示用シーンを解放する
        /// </summary>
        private void OnDisable() {
            EditorApplication.update -= TickAnimation;
            ReleasePreview();
        }

        /// <summary>
        /// 再生中のプレビューをEditor更新に接続する
        /// </summary>
        private void OnEnable() {
            EditorApplication.update += TickAnimation;
        }

        /// <summary>
        /// 表示領域内のマウス操作とクリップのドロップを処理する
        /// </summary>
        /// <param name="rect">プレビュー画像の表示領域</param>
        private void HandlePreviewInput(Rect rect) {
            var current = Event.current;
            var control = GUIUtility.GetControlID(FocusType.Passive, rect);
            if (current.type == EventType.MouseDown && rect.Contains(current.mousePosition) && current.button <= 2) {
                GUIUtility.hotControl = control;
                current.Use();
            }
            else if (current.type == EventType.MouseDrag && GUIUtility.hotControl == control) {
                if (current.button == 0 && !current.shift) {
                    _yaw = Mathf.Repeat(_yaw + current.delta.x * 0.6f + 180f, 360f) - 180f;
                    _pitch = Mathf.Clamp(_pitch + current.delta.y * 0.6f, -85f, 85f);
                }
                else {
                    var scale = Mathf.Max(0.01f, _bounds.extents.magnitude) * 2f / (Mathf.Max(1f, rect.height) * _zoom);
                    _pan += new Vector2(-current.delta.x, current.delta.y) * scale;
                }

                current.Use();
                Repaint();
            }
            else if (current.type == EventType.MouseUp && GUIUtility.hotControl == control) {
                GUIUtility.hotControl = 0;
                current.Use();
            }
            else if (current.type == EventType.ScrollWheel && rect.Contains(current.mousePosition)) {
                _zoom = Mathf.Clamp(_zoom * Mathf.Exp(-current.delta.y * 0.08f), 0.5f, 4f);
                current.Use();
                Repaint();
            }
            else if ((current.type == EventType.DragUpdated || current.type == EventType.DragPerform) && rect.Contains(current.mousePosition)) {
                var clip = DragAndDrop.objectReferences.OfType<AnimationClip>().FirstOrDefault();
                if (clip == null) {
                    return;
                }

                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                if (current.type == EventType.DragPerform) {
                    DragAndDrop.AcceptDrag();
                    _clip = clip;
                    Rebuild();
                }

                current.Use();
            }
        }

        /// <summary>
        /// クリップのコピーから姿勢に関係するカーブだけを再生する
        /// </summary>
        private void StartAnimation() {
            if (_clip == null) {
                return;
            }

            if (_clip.humanMotion && !_animator.isHuman) {
                _message = "This Humanoid clip requires a Humanoid Avatar.";
                return;
            }

            _previewClip = Instantiate(_clip);
            foreach (var binding in AnimationUtility.GetCurveBindings(_previewClip)) {
                if (binding.type != typeof(Transform) && binding.type != typeof(Animator)) {
                    AnimationUtility.SetEditorCurve(_previewClip, binding, null);
                }
            }

            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(_previewClip)) {
                AnimationUtility.SetObjectReferenceCurve(_previewClip, binding, null);
            }

            AnimationUtility.SetAnimationEvents(_previewClip, Array.Empty<AnimationEvent>());
            _graph = PlayableGraph.Create("Avatar Slot Preview");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _clipPlayable = AnimationClipPlayable.Create(_graph, _previewClip);
            _clipPlayable.SetApplyFootIK(false);
            _clipPlayable.SetApplyPlayableIK(false);
            AnimationPlayableOutput.Create(_graph, "Avatar Pose", _animator).SetSourcePlayable(_clipPlayable);
            _graph.Play();
            _time = 0;
            _lastUpdate = EditorApplication.timeSinceStartup;
            _playing = true;
            _graph.Evaluate(0f);
        }

        /// <summary>
        /// Editor時間でクリップをループ再生する
        /// </summary>
        private void TickAnimation() {
            if (!_playing || !_graph.IsValid()) {
                return;
            }

            var now = EditorApplication.timeSinceStartup;
            var time = (_time + Math.Min(now - _lastUpdate, 0.1) * _speed) % Math.Max(0.001, _previewClip.length);
            _lastUpdate = now;
            EvaluatePose(time);
        }

        /// <summary>
        /// 指定された時刻の姿勢を表示用の素体に適用する
        /// </summary>
        /// <param name="time">クリップ先頭からの秒数</param>
        private void EvaluatePose(double time) {
            _time = time;
            _clipPlayable.SetTime(_time);
            _graph.Evaluate(0f);
            Repaint();
        }

        /// <summary>
        /// 全スロットを一覧表示して、プレビュー内の設定だけを変更する
        /// </summary>
        private bool DrawSlots() {
            var changed = false;
            var sourceBone = _slot.GetComponentInParent<BoneComponent>(true);
            var source = sourceBone != null ? sourceBone.transform : _slot.transform.root;
            using var scroll = new EditorGUILayout.ScrollViewScope(_slotScroll, GUILayout.MaxHeight(126f));
            _slotScroll = scroll.scrollPosition;
            foreach (var slot in source.GetComponentsInChildren<AvatarSlot>(true)) {
                if (slot is not MeshAvatarSlot meshSlot) {
                    EditorGUILayout.LabelField(slot.Key, "Preview unavailable");
                    continue;
                }

                using (new EditorGUILayout.HorizontalScope()) {
                    var current = GetPreviewResolver(meshSlot)?.Prefab;
                    var replacement = (GameObject)EditorGUILayout.ObjectField(slot.Key, current, typeof(GameObject), false);
                    if (replacement != current) {
                        _overrides[meshSlot] = replacement;
                        changed = true;
                    }

                    using (new EditorGUI.DisabledScope(!_overrides.ContainsKey(meshSlot))) {
                        if (ToolbarIcon("TreeEditor.Refresh", "Reset", "Restore this slot's default")) {
                            _overrides.Remove(meshSlot);
                            changed = true;
                        }
                    }
                }
            }

            return changed;
        }

        /// <summary>
        /// 試着中の設定またはスロットの初期設定からResolverを取得する
        /// </summary>
        /// <param name="slot">対象のメッシュスロット</param>
        private IAvatarPreviewResolver GetPreviewResolver(MeshAvatarSlot slot) {
            return _overrides.TryGetValue(slot, out var prefab)
                ? slot.CreateMeshResolver(prefab)
                : slot.CreateDefaultResolver() as IAvatarPreviewResolver;
        }

        /// <summary>
        /// 現在のスロット設定から表示用コピーを作り直す
        /// </summary>
        private void Rebuild() {
            ReleasePreview();
            _message = null;
            try {
                var sourceBone = _slot.GetComponentInParent<BoneComponent>(true);
                var source = sourceBone != null ? sourceBone.transform : _slot.transform.root;
                _preview = new PreviewRenderUtility();
                _preview.camera.fieldOfView = 35f;
                _preview.lights[0].intensity = 1.4f;
                _preview.lights[0].transform.rotation = Quaternion.Euler(35f, 35f, 0f);
                _preview.lights[1].intensity = 0.7f;
                _preview.ambientColor = Color.gray;
                var transforms = new Dictionary<Transform, Transform>();
                var copy = CopyVisuals(source, null, transforms);
                BoneComponent bone = null;
                if (sourceBone != null && sourceBone.BoneRoot != null && transforms.TryGetValue(sourceBone.BoneRoot, out var boneRoot)) {
                    bone = copy.gameObject.AddComponent<BoneComponent>();
                    var serialized = new SerializedObject(bone);
                    serialized.FindProperty("_boneRoot").objectReferenceValue = boneRoot;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                foreach (var slot in source.GetComponentsInChildren<MeshAvatarSlot>(true)) {
                    var resolver = GetPreviewResolver(slot);
                    if (resolver == null) {
                        continue;
                    }

                    var parent = transforms[slot.transform];
                    if (!string.IsNullOrEmpty(resolver.ParentLocatorName)) {
                        var locator = source.GetComponentsInChildren<LocatorParts>(true)
                            .Select(parts => parts[resolver.ParentLocatorName]).FirstOrDefault(value => value != null);
                        parent = locator != null && transforms.TryGetValue(locator, out var mapped) ? mapped : copy;
                    }

                    var part = CopyVisuals(resolver.Prefab.transform, parent, new Dictionary<Transform, Transform>());
                    part.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    part.localScale = Vector3.one;
                    bone?.MergeBones(part.gameObject, resolver.Key);
                }

                var renderers = copy.GetComponentsInChildren<Renderer>().Where(renderer => renderer.enabled).ToArray();
                _bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(Vector3.zero, Vector3.one);
                foreach (var renderer in renderers) {
                    _bounds.Encapsulate(renderer.bounds);
                }

                var sourceAnimator = source.GetComponent<Animator>();
                _animator = copy.gameObject.AddComponent<Animator>();
                _animator.avatar = sourceAnimator != null ? sourceAnimator.avatar : null;
                _animator.applyRootMotion = false;
                _animator.fireEvents = false;
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                StartAnimation();
            }
            catch (Exception exception) {
                ReleasePreview();
                _message = exception.Message;
                Debug.LogException(exception);
            }
        }

        /// <summary>
        /// Transformと表示に必要な情報だけをコピーする
        /// </summary>
        /// <param name="source">コピー元のルート</param>
        /// <param name="parent">プレビュー側の親</param>
        /// <param name="transforms">コピー済みTransformの対応表</param>
        private Transform CopyVisuals(Transform source, Transform parent, Dictionary<Transform, Transform> transforms) {
            var copy = new GameObject(source.name).transform;
            if (parent == null) {
                _preview.AddSingleGO(copy.gameObject);
            }
            else {
                copy.SetParent(parent, false);
            }

            CopyTransforms(source, copy, transforms);
            foreach (var pair in transforms) {
                CopyRenderers(pair.Key, pair.Value, transforms);
            }

            if (source.TryGetComponent<MeshParts>(out var parts)) {
                var copiedParts = copy.gameObject.AddComponent<MeshParts>();
                copiedParts.boneRoot = Map(parts.boneRoot, transforms);
                copiedParts.uniqueBoneInfos = parts.uniqueBoneInfos.Select(info => new MeshParts.UniqueBoneInfo {
                    constraintMask = info.constraintMask,
                    targetBones = info.targetBones.Select(value => Map(value, transforms)).Where(value => value != null).ToArray()
                }).ToArray();
            }

            return copy;
        }

        /// <summary>
        /// ローカル姿勢と有効状態を子階層までコピーする
        /// </summary>
        /// <param name="source">コピー元のTransform</param>
        /// <param name="copy">プレビュー側のTransform</param>
        /// <param name="transforms">コピー済みTransformの対応表</param>
        private static void CopyTransforms(Transform source, Transform copy, Dictionary<Transform, Transform> transforms) {
            copy.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            copy.localScale = source.localScale;
            copy.gameObject.SetActive(source.gameObject.activeSelf);
            transforms.Add(source, copy);
            foreach (Transform child in source) {
                var childCopy = new GameObject(child.name).transform;
                childCopy.SetParent(copy, false);
                CopyTransforms(child, childCopy, transforms);
            }
        }

        /// <summary>
        /// 共有アセットは読み取り専用で参照し、骨はコピー内に解決する
        /// </summary>
        /// <param name="source">コピー元のTransform</param>
        /// <param name="copy">プレビュー側のTransform</param>
        /// <param name="transforms">コピー済みTransformの対応表</param>
        private static void CopyRenderers(Transform source, Transform copy, Dictionary<Transform, Transform> transforms) {
            if (source.TryGetComponent<MeshFilter>(out var filter) && source.TryGetComponent<MeshRenderer>(out var meshRenderer)) {
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                EditorUtility.CopySerialized(meshRenderer, copy.gameObject.AddComponent<MeshRenderer>());
            }

            if (source.TryGetComponent<SkinnedMeshRenderer>(out var skinned)) {
                var renderer = copy.gameObject.AddComponent<SkinnedMeshRenderer>();
                EditorUtility.CopySerialized(skinned, renderer);
                renderer.bones = skinned.bones.Select(value => Map(value, transforms)).ToArray();
                renderer.rootBone = Map(skinned.rootBone, transforms);
                renderer.updateWhenOffscreen = true;
            }
        }

        /// <summary>
        /// コピー内に存在するTransformだけを返す
        /// </summary>
        /// <param name="source">コピー元のTransform</param>
        /// <param name="transforms">コピー済みTransformの対応表</param>
        private static Transform Map(Transform source, Dictionary<Transform, Transform> transforms) {
            return source != null && transforms.TryGetValue(source, out var copy) ? copy : null;
        }

        /// <summary>
        /// 専用シーンと描画リソースを解放する
        /// </summary>
        private void ReleasePreview() {
            _playing = false;
            if (_graph.IsValid()) {
                _graph.Destroy();
            }

            if (_previewClip != null) {
                DestroyImmediate(_previewClip);
                _previewClip = null;
            }

            _preview?.Cleanup();
            _preview = null;
            _animator = null;
        }
    }
}
