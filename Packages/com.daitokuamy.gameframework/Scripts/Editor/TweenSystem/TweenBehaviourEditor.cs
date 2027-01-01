using System.Collections.Generic;
using GameFramework.TweenSystem;
using UnityEditor;
using UnityEngine;

namespace GameFramework.Editor.TweenSystem {
    /// <summary>
    /// TweenBehaviourのPreview操作を提供するInspector
    /// </summary>
    [CustomEditor(typeof(TweenBehaviour), true)]
    public sealed class TweenBehaviourEditor : UnityEditor.Editor {
        private readonly List<TweenBehaviour> _previewTargets = new();
        private double _lastUpdateTime;
        private bool _isPreviewing;
        private bool _ownsAnimationMode;

        /// <inheritdoc/>
        public override void OnInspectorGUI() {
            DrawDefaultInspector();

            var tweenBehaviour = (TweenBehaviour)target;
            if (!tweenBehaviour.SupportsEditorPreview) {
                return;
            }

            EditorGUILayout.Space();
            var anotherPreviewIsActive = !_isPreviewing && AnimationMode.InAnimationMode();
            var previewUnavailable = EditorApplication.isPlayingOrWillChangePlaymode || anotherPreviewIsActive;
            using (new EditorGUI.DisabledScope(previewUnavailable)) {
                var rowRect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
                var buttonRect = new Rect(rowRect.x, rowRect.y, 110.0f, rowRect.height);
                var timelineRect = new Rect(buttonRect.xMax + 4.0f, rowRect.y, rowRect.width - buttonRect.width - 4.0f, rowRect.height);

                var buttonText = anotherPreviewIsActive ? "Preview Active" : _isPreviewing ? "Stop All" : "Preview All";
                var preview = GUI.Toggle(buttonRect, _isPreviewing, buttonText, EditorStyles.miniButton);
                if (preview != _isPreviewing) {
                    if (preview) {
                        StartPreview(tweenBehaviour);
                    }
                    else {
                        StopPreview();
                    }
                }

                EditorGUI.ProgressBar(timelineRect, tweenBehaviour.EditorPreviewProgress, string.Empty);
            }
        }

        /// <summary>
        /// Inspector無効化時処理
        /// </summary>
        private void OnDisable() {
            StopPreview(true);
        }

        /// <summary>
        /// Previewを開始する
        /// </summary>
        /// <param name="tweenBehaviour">プレビューを開始する TweenBehaviour</param>
        private void StartPreview(TweenBehaviour tweenBehaviour) {
            AnimationMode.StartAnimationMode();
            _ownsAnimationMode = true;
            var previewStartTime = EditorApplication.timeSinceStartup;

            try {
                _previewTargets.Clear();
                var tweenBehaviours = tweenBehaviour.GetComponents<TweenBehaviour>();
                for (var i = 0; i < tweenBehaviours.Length; i++) {
                    if (tweenBehaviours[i].SupportsEditorPreview) {
                        _previewTargets.Add(tweenBehaviours[i]);
                    }
                }

                var registry = new TweenPreviewPropertyRegistry();
                for (var i = 0; i < _previewTargets.Count; i++) {
                    _previewTargets[i].RegisterEditorPreviewProperties(registry);
                }

                for (var i = 0; i < _previewTargets.Count; i++) {
                    _previewTargets[i].BeginEditorPreview(previewStartTime);
                }
            }
            catch {
                StopPreview();
                throw;
            }

            _lastUpdateTime = previewStartTime;
            _isPreviewing = true;
            EditorApplication.update += UpdatePreview;
            EditorApplication.focusChanged += OnEditorFocusChanged;
            Selection.selectionChanged += OnSelectionChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        /// <summary>
        /// Previewを停止する
        /// </summary>
        /// <param name="delayAnimationModeStop">AnimationMode の終了を遅延させる場合は true</param>
        private void StopPreview(bool delayAnimationModeStop = false) {
            EditorApplication.update -= UpdatePreview;
            EditorApplication.focusChanged -= OnEditorFocusChanged;
            Selection.selectionChanged -= OnSelectionChanged;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

            for (var i = 0; i < _previewTargets.Count; i++) {
                _previewTargets[i]?.EndEditorPreview();
            }

            _previewTargets.Clear();
            _isPreviewing = false;

            if (_ownsAnimationMode) {
                if (delayAnimationModeStop) {
                    EditorApplication.delayCall += AnimationMode.StopAnimationMode;
                }
                else if (AnimationMode.InAnimationMode()) {
                    AnimationMode.StopAnimationMode();
                }
            }

            _ownsAnimationMode = false;
            SceneView.RepaintAll();
            if (!delayAnimationModeStop) {
                Repaint();
            }
        }

        /// <summary>
        /// Previewを更新する
        /// </summary>
        private void UpdatePreview() {
            if (_previewTargets.Count == 0 || !_ownsAnimationMode || !AnimationMode.InAnimationMode()) {
                StopPreview();
                return;
            }

            var currentTime = EditorApplication.timeSinceStartup;
            var deltaTime = currentTime - _lastUpdateTime;
            _lastUpdateTime = currentTime;
            for (var i = 0; i < _previewTargets.Count; i++) {
                var previewTarget = _previewTargets[i];
                if (previewTarget == null) {
                    StopPreview();
                    return;
                }

                previewTarget.TickEditorPreview((float)deltaTime);
            }

            SceneView.RepaintAll();
            Repaint();
        }

        /// <summary>
        /// Unity Editorのフォーカス変更時処理
        /// </summary>
        /// <param name="hasFocus">Editor にフォーカスがある場合は true</param>
        private void OnEditorFocusChanged(bool hasFocus) {
            if (!hasFocus) {
                StopPreview();
            }
        }

        /// <summary>
        /// 選択変更時処理
        /// </summary>
        private void OnSelectionChanged() {
            StopPreview();
        }

        /// <summary>
        /// Play Mode状態変更時処理
        /// </summary>
        /// <param name="state">変更後の Play Mode 状態</param>
        private void OnPlayModeStateChanged(PlayModeStateChange state) {
            if (state == PlayModeStateChange.ExitingEditMode) {
                StopPreview();
            }
        }
    }
}
