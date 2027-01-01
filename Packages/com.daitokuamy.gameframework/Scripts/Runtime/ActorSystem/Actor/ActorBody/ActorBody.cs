using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// GameObjectを制御するためのクラス
    /// </summary>
    public sealed class ActorBody : IDisposable {
        private readonly Dictionary<Type, IActorBodyComponent> _componentDict = new(32);
        private readonly List<IActorBodyComponent> _components = new(32);
        private readonly List<IActorBodyComponent> _standbyComponents = new(32);

        private ObservableEvent _changedCompositionEvent = new();

        private bool _attachedToActor;
        private bool _disposed;
        private float _baseScale = 1.0f;
        private Vector3 _deformationScale = Vector3.one;
        private bool _isVisible = true;
        private LocatorComponent _locatorComponent;

        /// <summary>GameObjectが階層内でアクティブか</summary>
        public bool IsActive => !_disposed && GameObject != null && GameObject.activeInHierarchy;

        /// <summary>自身のアクティブ状態</summary>
        public bool IsActiveSelf => GameObject.activeSelf;
        /// <summary>表示状態</summary>
        public bool IsVisible {
            get => _isVisible;
            set {
                if (_isVisible == value) {
                    return;
                }

                _isVisible = value;
                ApplyVisibility();
            }
        }
        /// <summary>ロケーター情報</summary>
        public LocatorComponent Locators => _locatorComponent;
        /// <summary>LayeredTime</summary>
        public LayeredTime LayeredTime { get; }
        /// <summary>GameObject参照</summary>
        public GameObject GameObject { get; private set; }
        /// <summary>Transform参照</summary>
        public Transform Transform => GameObject.transform;
        /// <summary>Body内のDeltaTime</summary>
        public float DeltaTime => LayeredTime?.DeltaTime ?? Time.deltaTime;
        /// <summary>Body内のTimeScale</summary>
        public float TimeScale => LayeredTime?.TimeScale ?? Time.timeScale;
        /// <summary>カスタムデータ</summary>
        public object CustomData { get; set; } = null;

        /// <summary>座標</summary>
        public Vector3 Position {
            get => Transform.position;
            set => Transform.position = value;
        }
        /// <summary>座標(ローカル)</summary>
        public Vector3 LocalPosition {
            get => Transform.localPosition;
            set => Transform.localPosition = value;
        }
        /// <summary>姿勢</summary>
        public Quaternion Rotation {
            get => Transform.rotation;
            set => Transform.rotation = value;
        }
        /// <summary>姿勢(ローカル)</summary>
        public Quaternion LocalRotation {
            get => Transform.localRotation;
            set => Transform.localRotation = value;
        }
        /// <summary>向き</summary>
        public Vector3 EulerAngles {
            get => Transform.eulerAngles;
            set => Transform.eulerAngles = value;
        }
        /// <summary>向き(ローカル)</summary>
        public Vector3 LocalEulerAngles {
            get => Transform.localEulerAngles;
            set => Transform.localEulerAngles = value;
        }
        /// <summary>基本スケール</summary>
        public float BaseScale {
            get => _baseScale;
            set {
                _baseScale = value;
                Transform.localScale = _baseScale * _deformationScale;
            }
        }
        /// <summary>変形用スケール</summary>
        public Vector3 DeformationScale {
            get => _deformationScale;
            set {
                _deformationScale = value;
                BaseScale = _baseScale;
            }
        }
        /// <summary>Transformのスケール</summary>
        public Vector3 LocalScale {
            get => Transform.localScale;
            set {
                _deformationScale = value;
                BaseScale = 1.0f;
            }
        }

        /// <summary>Bodyの階層やPartsの変更が完了した際の通知</summary>
        public IReadOnlyObservableEvent ChangedCompositionEvent => _changedCompositionEvent;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="gameObject">制御対象のGameObject</param>
        /// <param name="builder">追加構成を組み立てるBuilder</param>
        public ActorBody(GameObject gameObject, IActorBodyBuilder builder = null) {
            GameObject = gameObject;
            GameObject.SetActive(true);
            LayeredTime = new LayeredTime();

            _componentDict.Clear();

            // 含まれているBodyComponentのリストを取得して辞書登録
            var components = gameObject.GetComponentsInChildren<IActorBodyComponent>(true);
            foreach (var component in components) {
                _componentDict.Add(component.GetType(), component);
                _standbyComponents.Add(component);
            }

            // デフォルトのコンポーネントを追加
            CreateDefaultComponents();

            // builder指定されていたらそこでも構築
            if (builder != null) {
                builder.Build(this, GameObject);
            }

            // Dispatcherの生成
            var dispatcher = gameObject.AddComponent<ActorBodyDispatcher>();
            dispatcher.Initialize(this);

            // Componentリストのリフレッシュ
            RefreshComponents();
        }

        /// <summary>
        /// Bodyの階層やPartsを変更した後に構成変更を通知
        /// </summary>
        public void NotifyCompositionChanged() {
            if (_disposed) {
                return;
            }

            if (!_isVisible) {
                ApplyVisibility();
            }

            _changedCompositionEvent.Invoke();
        }

        /// <summary>
        /// アクティブ状態の設定
        /// </summary>
        public void SetActive(bool active) {
            if (!_disposed && GameObject != null) {
                GameObject.SetActive(active);
            }
        }

        /// <summary>
        /// Componentの取得
        /// </summary>
        public TComponent GetComponent<TComponent>()
            where TComponent : Component {
            return GameObject.GetComponent<TComponent>();
        }

        /// <summary>
        /// Componentの取得
        /// </summary>
        public TComponent GetComponentInChildren<TComponent>(bool includeInactive = false)
            where TComponent : Component {
            return GameObject.GetComponentInChildren<TComponent>(includeInactive);
        }

        /// <summary>
        /// Componentの取得
        /// </summary>
        public TComponent[] GetComponentsInChildren<TComponent>(bool includeInactive = false)
            where TComponent : Component {
            return GameObject.GetComponentsInChildren<TComponent>(includeInactive);
        }

        /// <summary>
        /// BodyComponentの取得
        /// </summary>
        public TBodyComponent GetBodyComponent<TBodyComponent>()
            where TBodyComponent : IActorBodyComponent {
            var searchType = typeof(TBodyComponent);
            if (!_componentDict.TryGetValue(searchType, out var component)) {
                // 見つからなければ継承関係を探す
                foreach (var c in _components) {
                    if (searchType.IsAssignableFrom(c.GetType())) {
                        return (TBodyComponent)c;
                    }
                }

                return default;
            }

            return (TBodyComponent)component;
        }

        /// <summary>
        /// BodyComponentが追加済みかチェック
        /// </summary>
        public bool ContainsBodyComponent(Type type) {
            return _componentDict.ContainsKey(type);
        }

        /// <summary>
        /// BodyComponentが追加済みかチェック
        /// </summary>
        public bool ContainsBodyComponent<TBodyComponent>()
            where TBodyComponent : IActorBodyComponent {
            return _componentDict.ContainsKey(typeof(TBodyComponent));
        }

        /// <summary>
        /// BodyComponentの追加
        /// </summary>
        public void AddBodyComponent<TBodyComponent>(TBodyComponent component)
            where TBodyComponent : ActorBodyComponent {
            var type = typeof(TBodyComponent);
            if (!_componentDict.TryAdd(type, component)) {
                throw new InvalidOperationException($"ActorBody component {type} has already been added.");
            }

            _standbyComponents.Add(component);
        }

        /// <summary>
        /// シリアライズ可能なBodyComponentの追加
        /// </summary>
        public void AddSerializedBodyComponent<TBodyComponent>()
            where TBodyComponent : SerializedActorBodyComponent {
            var type = typeof(TBodyComponent);
            if (_componentDict.ContainsKey(type)) {
                throw new InvalidOperationException($"ActorBody component {type} has already been added.");
            }

            var component = GameObject.AddComponent<TBodyComponent>();
            _componentDict.Add(type, component);
            _standbyComponents.Add(component);
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;

            // 初期化時に参照したComponentが有効なうちに依存側から解放する
            for (var i = _components.Count - 1; i >= 0; i--) {
                _components[i].Dispose();
            }

            _components.Clear();
            _componentDict.Clear();
            _changedCompositionEvent = new();
            LayeredTime.Dispose();
            Object.Destroy(GameObject);
            GameObject = null;
        }

        /// <summary>
        /// Actorからの更新に関連付け、同じActorBodyの重複更新を防ぐ
        /// </summary>
        internal void AttachToActor() {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(ActorBody));
            }

            if (_attachedToActor) {
                throw new InvalidOperationException("The actor body is already attached to an actor.");
            }

            _attachedToActor = true;
        }

        /// <summary>
        /// Actorからの更新との関連付けを解除する
        /// </summary>
        internal void DetachFromActor() {
            _attachedToActor = false;
        }

        /// <summary>
        /// BodyComponentの通常更新
        /// </summary>
        internal void Tick() {
            if (!IsActive) {
                return;
            }

            RefreshComponents();
            var deltaTime = LayeredTime.DeltaTime;
            for (var i = 0; i < _components.Count; i++) {
                var component = _components[i];
                component.Tick(deltaTime);
            }
        }

        /// <summary>
        /// BodyComponentの後更新
        /// </summary>
        internal void LateTick() {
            if (!IsActive) {
                return;
            }

            RefreshComponents();
            var deltaTime = LayeredTime.DeltaTime;
            for (var i = 0; i < _components.Count; i++) {
                var component = _components[i];
                component.LateTick(deltaTime);
            }
        }

        /// <summary>
        /// Componentリストのリフレッシュ
        /// </summary>
        private void RefreshComponents() {
            if (_standbyComponents.Count <= 0) {
                return;
            }

            int Comparision(IActorBodyComponent a, IActorBodyComponent b) {
                return a.ExecutionOrder.CompareTo(b.ExecutionOrder);
            }

            _standbyComponents.Sort(Comparision);
            for (var i = 0; i < _standbyComponents.Count; i++) {
                _standbyComponents[i].Initialize(this);
            }

            _components.AddRange(_standbyComponents);
            _components.Sort(Comparision);
            _standbyComponents.Clear();
        }

        /// <summary>
        /// デフォルト設定すべきComponentを生成
        /// </summary>
        private void CreateDefaultComponents() {
            AddBodyComponent(_locatorComponent = new LocatorComponent());
            AddBodyComponent(new PropertyComponent());
            AddBodyComponent(new MaterialComponent());
            AddBodyComponent(new AttachmentComponent());
            AddBodyComponent(new GimmickComponent());

            // GizmoDispatcherを追加
            if (GameObject.GetComponent<GizmoDispatcher>() == null) {
                GameObject.AddComponent<GizmoDispatcher>();
            }
        }

        /// <summary>
        /// Body配下のRendererに表示状態を反映
        /// </summary>
        private void ApplyVisibility() {
            foreach (var renderer in GetComponentsInChildren<Renderer>(true)) {
                renderer.enabled = _isVisible;
            }
        }
    }
}
