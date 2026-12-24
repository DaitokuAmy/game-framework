using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework.NavigationSystem;
using GameFramework.UISystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.Tests {
    /// <summary>
    /// UI Engine の Tick、Presenter の寿命と Navigation 連携を検証する
    /// </summary>
    public sealed class UIEngineTests {
        /// <summary>
        /// 重ねた画面の移動先を画面内に限定し、閉じたときに背面の選択を復元することを検証する
        /// </summary>
        [Test]
        public void SharedFocus_RestoresPreviousScreenSelectionWhenDialogCloses() {
            var previousEventSystem = EventSystem.current;
            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            var eventSystem = eventSystemObject.GetComponent<EventSystem>();
            EventSystem.current = eventSystem;
            var prefab = CreatePrefab();
            try {
                var screen = prefab.GetComponent<UIScreen>();
                prefab.AddComponent<SelectableNavigationGroup>();
                screen.DefaultFocus = AddButton("Default");
                AddButton("Second");
                var focus = new UIScreenFocus();
                var loader = new PrefabLoader(prefab);
                using var screens = new UIScreenEngine(loader, null, focus);
                using var dialogs = new UIDialogEngine(loader, null, 0, focus);
                var screenPresenter = new TestPresenter();
                Drain(screens.LoadAsync<UIScreen, TestPresenter>(() => screenPresenter), screens.Tick);
                Drain(screens.ShowAsync<TestPresenter>(immediate: true), screens.Tick);
                var first = eventSystem.currentSelectedGameObject;
                Assert.That(first, Is.Not.Null);
                var second = first.transform.parent.Find("Second").gameObject;
                eventSystem.SetSelectedGameObject(second);

                Drain(screens.LoadAsync<UIScreen, OverlayPresenter>(() => new OverlayPresenter()), screens.Tick);
                Drain(screens.ShowAsync<OverlayPresenter>(immediate: true), screens.Tick);
                var overlaySelection = eventSystem.currentSelectedGameObject;
                Assert.That(overlaySelection, Is.Not.Null);
                Assert.That(overlaySelection, Is.Not.SameAs(first));
                Assert.That(overlaySelection.GetComponent<Button>().FindSelectableOnRight().transform.parent, Is.SameAs(overlaySelection.transform.parent));
                Assert.That(second.GetComponent<Button>().IsInteractable(), Is.True);
                Drain(screens.HideAsync<OverlayPresenter>(immediate: true), screens.Tick);
                Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(second));

                var dialogPresenter = new TestDialog();
                var dialog = dialogs.ShowAsync<UIScreen, TestDialog, int, int>(() => dialogPresenter, 1);
                for (var i = 0; i < 20 && (eventSystem.currentSelectedGameObject == second || !dialogPresenter.IsActive); i++) {
                    dialogs.Tick(0.016f);
                }

                Assert.That(eventSystem.currentSelectedGameObject, Is.Not.Null);
                Assert.That(eventSystem.currentSelectedGameObject.name, Is.EqualTo("Default"));
                Assert.That(eventSystem.currentSelectedGameObject, Is.Not.SameAs(first));
                var dialogButton = eventSystem.currentSelectedGameObject.GetComponent<Button>();
                Assert.That(dialogButton.FindSelectableOnRight().transform.parent, Is.SameAs(dialogButton.transform.parent));
                Assert.That(second.GetComponent<Button>().IsInteractable(), Is.True);
                Assert.That(second.GetComponentInParent<UIScreen>().transform.parent.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
                dialogPresenter.Accept();
                for (var i = 0; i < 20 && dialog.Status == UniTaskStatus.Pending; i++) {
                    dialogs.Tick(0.016f);
                }

                Assert.That(dialog.GetAwaiter().GetResult(), Is.EqualTo(1));
                Assert.That(second.GetComponent<Button>().IsInteractable(), Is.True);
                Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(second));
                eventSystem.SetSelectedGameObject(null);
                Assert.That(focus.TryFocusDefault(), Is.True);
                Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(first));
            }
            finally {
                Object.Destroy(prefab);
                Object.Destroy(eventSystemObject);
                if (previousEventSystem != null) {
                    EventSystem.current = previousEventSystem;
                }
            }

            Button AddButton(string name) {
                var button = new GameObject(name, typeof(RectTransform), typeof(Button));
                button.transform.SetParent(prefab.transform, false);
                ((RectTransform)button.transform).anchoredPosition = name == "Second" ? new Vector2(150.0f, 0.0f) : Vector2.zero;
                return button.GetComponent<Button>();
            }
        }

        [Test]
        public void Screen_ChangesStateOnlyOnTickAndKeepsPanelSelection() {
            var prefab = CreatePrefab();
            var panelObject = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
            panelObject.transform.SetParent(prefab.transform, false);
            panelObject.AddComponent<UIPanel>();
            try {
                var loader = new PrefabLoader(prefab);
                var presenter = new TestPresenter();
                using var engine = new UIScreenEngine(loader, null);
                var load = engine.LoadAsync<UIScreen, TestPresenter>(() => presenter);
                Assert.That(loader.LoadCount, Is.Zero);
                Drain(load, engine.Tick);
                Assert.That(presenter.Panel, Is.Not.Null);
                Assert.That(presenter.ActiveCount, Is.Zero);

                var show = engine.ShowAsync<TestPresenter>(immediate: true);
                Assert.That(presenter.ActiveCount, Is.Zero);
                Drain(show, engine.Tick);
                Drain(presenter.Panel.ShowAsync(), engine.Tick);
                Assert.That(presenter.Panel.IsVisible, Is.True);
                Assert.That(presenter.PanelPresenter.IsActive, Is.True);

                var hide = engine.HideAsync<TestPresenter>(immediate: true);
                UniTask reopen = default;
                var completed = false;
                hide.GetAwaiter().OnCompleted(() => {
                    completed = true;
                    Assert.That(engine.IsVisible<TestPresenter>(), Is.False);
                    reopen = engine.ShowAsync<TestPresenter>(immediate: true);
                });
                Drain(hide, engine.Tick);
                Assert.That(completed, Is.True);
                Assert.That(presenter.PanelPresenter.IsActive, Is.False);
                Assert.That(reopen.Status, Is.EqualTo(UniTaskStatus.Pending));
                Drain(reopen, engine.Tick);
                Assert.That(presenter.Panel.IsVisible, Is.True);
                Assert.That(presenter.PanelPresenter.IsActive, Is.True);
                Assert.That(loader.LoadCount, Is.EqualTo(1));

                Drain(engine.UnloadAsync<TestPresenter>(), engine.Tick);
                Assert.That(loader.UnloadCount, Is.EqualTo(1));
                Assert.That(engine.TryGetPresenter<TestPresenter>(out _), Is.False);
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        [Test]
        public void Navigation_ImmediateTransitionWaitsForScreenEngine() {
            var prefab = CreatePrefab();
            try {
                using var engine = new UIScreenEngine(new PrefabLoader(prefab), null);
                Drain(engine.LoadAsync<UIScreen, TestPresenter>(() => new TestPresenter()), engine.Tick);
                var navigationBuilder = NavigationEngineBuilder.Create()
                    .SetRoot<TestRoot>(1, root => root.AddSession<TestSession>(2,
                        session => session.AddScreen<TestScreenNode>(3)));
#if USE_VCONTAINER
                var containerBuilder = new ContainerBuilder();
                containerBuilder.RegisterInstance(engine);
                using var services = containerBuilder.Build();
#else
                using var services = new ServiceContainer();
                services.RegisterInstance(engine);
#endif
                using var navigation = navigationBuilder.Build(services);
                var transition = navigation.TransitionTo(3, new NavigationTransitionOptions(immediate: true));
                navigation.Tick();
                Assert.That(transition.IsDone, Is.False);
                Assert.That(engine.IsVisible<TestPresenter>(), Is.False);

                for (var i = 0; i < 20 && !transition.IsDone; i++) {
                    engine.Tick(0.016f);
                    navigation.Tick();
                }

                Assert.That(transition.IsDone, Is.True);
                Assert.That(transition.Exception, Is.Null);
                Assert.That(engine.IsVisible<TestPresenter>(), Is.True);
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        [Test]
        public void Dialog_CompletesAfterCloseAndRetainsPreloadedInstance() {
            var prefab = CreatePrefab();
            try {
                var loader = new PrefabLoader(prefab);
                var presenter = new TestDialog();
                using var engine = new UIDialogEngine(loader, null);
                Drain(engine.LoadAsync<UIScreen, TestDialog>(() => presenter), engine.Tick);

                var show = engine.ShowAsync<UIScreen, TestDialog, int, int>(42);
                for (var i = 0; i < 20 && !presenter.IsActive; i++) {
                    engine.Tick(0.016f);
                }

                Assert.That(presenter.IsActive, Is.True);
                Assert.That(presenter.SortingOrderAtPreShow, Is.EqualTo(5000));
                presenter.Accept();
                Assert.That(show.Status, Is.EqualTo(UniTaskStatus.Pending));
                for (var i = 0; i < 20 && show.Status == UniTaskStatus.Pending; i++) {
                    engine.Tick(0.016f);
                }

                Assert.That(show.Status, Is.EqualTo(UniTaskStatus.Succeeded));
                Assert.That(show.GetAwaiter().GetResult(), Is.EqualTo(42));
                Assert.That(presenter.IsActive, Is.False);
                Assert.That(loader.LoadCount, Is.EqualTo(1));
                Assert.That(loader.UnloadCount, Is.Zero);
                Drain(engine.UnloadAsync<TestDialog>(), engine.Tick);
                Assert.That(loader.UnloadCount, Is.EqualTo(1));
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        /// <summary>
        /// 次の Dialog のロードが終わる前に表示中の Dialog を閉じられることを検証する
        /// </summary>
        [Test]
        public void Dialog_PendingLoadDoesNotDelayClosingAnOpenDialog() {
            var prefab = CreatePrefab();
            try {
                var loader = new PrefabLoader(prefab);
                using var engine = new UIDialogEngine(loader, null);
                var firstPresenter = new TestDialog();
                var secondPresenter = new TestDialog();
                var presenters = new Queue<TestDialog>(new[] { firstPresenter, secondPresenter });
                Drain(engine.LoadAsync<UIScreen, TestDialog>(presenters.Dequeue), engine.Tick);
                var first = engine.ShowAsync<UIScreen, TestDialog, int, int>(1);
                for (var i = 0; i < 20 && !firstPresenter.IsActive; i++) {
                    engine.Tick(0.016f);
                }

                Assert.That(firstPresenter.IsActive, Is.True);
                var pending = new UniTaskCompletionSource<GameObject>();
                loader.PendingLoad = pending;
                var second = engine.ShowAsync<UIScreen, TestDialog, int, int>(2);
                engine.Tick(0.016f);
                Assert.That(loader.LoadCount, Is.EqualTo(2));

                firstPresenter.Accept();
                for (var i = 0; i < 20 && first.Status == UniTaskStatus.Pending; i++) {
                    engine.Tick(0.016f);
                }

                Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Succeeded));
                Assert.That(first.GetAwaiter().GetResult(), Is.EqualTo(1));
                Assert.That(firstPresenter.IsActive, Is.False);
                Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Pending));
                Assert.That(secondPresenter.IsActive, Is.False);

                pending.TrySetResult(prefab);
                for (var i = 0; i < 20 && !secondPresenter.IsActive; i++) {
                    engine.Tick(0.016f);
                }

                Assert.That(secondPresenter.IsActive, Is.True);
                secondPresenter.Accept();
                for (var i = 0; i < 20 && second.Status == UniTaskStatus.Pending; i++) {
                    engine.Tick(0.016f);
                }

                Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Succeeded));
                Assert.That(second.GetAwaiter().GetResult(), Is.EqualTo(2));
                Assert.That(loader.UnloadCount, Is.EqualTo(1));
                Drain(engine.UnloadAsync<TestDialog>(), engine.Tick);
                Assert.That(loader.UnloadCount, Is.EqualTo(2));
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        /// <summary>
        /// 表示前のキャンセルで先読み済み View の予約が解放されることを検証する
        /// </summary>
        [Test]
        public void Dialog_CanceledBeforeShowReturnsPreloadedInstance() {
            var prefab = CreatePrefab();
            try {
                var loader = new PrefabLoader(prefab);
                using var engine = new UIDialogEngine(loader, null);
                var presenter = new TestDialog();
                Drain(engine.LoadAsync<UIScreen, TestDialog>(() => presenter), engine.Tick);

                using var cancellation = new CancellationTokenSource();
                var canceled = engine.ShowAsync<UIScreen, TestDialog, int, int>(() => new TestDialog(), 1, cancellation.Token);
                engine.Tick(0.016f);
                cancellation.Cancel();
                engine.Tick(0.016f);
                Assert.Throws<OperationCanceledException>(() => canceled.GetAwaiter().GetResult());
                Assert.That(engine.IsLoaded<TestDialog>(), Is.True);
                Assert.That(loader.UnloadCount, Is.Zero);

                var retry = engine.ShowAsync<UIScreen, TestDialog, int, int>(() => new TestDialog(), 2);
                for (var i = 0; i < 20 && !presenter.IsActive; i++) {
                    engine.Tick(0.016f);
                }

                Assert.That(presenter.IsActive, Is.True);
                Assert.That(loader.LoadCount, Is.EqualTo(1));
                presenter.Accept();
                for (var i = 0; i < 20 && retry.Status == UniTaskStatus.Pending; i++) {
                    engine.Tick(0.016f);
                }

                Assert.That(retry.GetAwaiter().GetResult(), Is.EqualTo(2));
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        [Test]
        public void Screen_CanceledLoadReleasesPrefabBeforeReturningCancellation() {
            var prefab = CreatePrefab();
            try {
                var pending = new UniTaskCompletionSource<GameObject>();
                var loader = new PrefabLoader(prefab) { PendingLoad = pending };
                using var engine = new UIScreenEngine(loader, null);
                using var cancellation = new CancellationTokenSource();
                var load = engine.LoadAsync<UIScreen, TestPresenter>(() => new TestPresenter(), cancellation.Token);
                engine.Tick(0.016f);
                cancellation.Cancel();
                Assert.That(load.Status, Is.EqualTo(UniTaskStatus.Pending));
                pending.TrySetResult(prefab);
                Assert.That(loader.UnloadCount, Is.Zero);
                engine.Tick(0.016f);
                Assert.That(loader.UnloadCount, Is.EqualTo(1));
                Assert.Throws<OperationCanceledException>(() => load.GetAwaiter().GetResult());
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        [Test]
        public void Screen_OperationsForDifferentPresentersAdvanceIndependently() {
            var prefab = CreatePrefab();
            try {
                var pending = new UniTaskCompletionSource<GameObject>();
                var loader = new PrefabLoader(prefab) { PendingLoad = pending };
                using var engine = new UIScreenEngine(loader, null);
                var first = engine.LoadAsync<UIScreen, TestPresenter>(() => new TestPresenter());
                engine.Tick(0.016f);
                Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Pending));

                loader.PendingLoad = null;
                var second = engine.LoadAsync<UIScreen, FailingPresenter>(() => new FailingPresenter());
                Drain(second, engine.Tick);
                Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Pending));
                pending.TrySetResult(prefab);
                Drain(first, engine.Tick);
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        [Test]
        public void Screen_FailedShowLeavesScreenReadyForRetry() {
            var prefab = CreatePrefab();
            try {
                var presenter = new FailingPresenter();
                using var engine = new UIScreenEngine(new PrefabLoader(prefab), null);
                Drain(engine.LoadAsync<UIScreen, FailingPresenter>(() => presenter), engine.Tick);

                var failed = engine.ShowAsync<FailingPresenter>(immediate: true);
                engine.Tick(0.016f);
                Assert.That(failed.Status, Is.EqualTo(UniTaskStatus.Faulted));
                Assert.Throws<InvalidOperationException>(() => failed.GetAwaiter().GetResult());
                Assert.That(engine.IsVisible<FailingPresenter>(), Is.False);

                Drain(engine.ShowAsync<FailingPresenter>(immediate: true), engine.Tick);
                Assert.That(engine.IsVisible<FailingPresenter>(), Is.True);
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        [Test]
        public void Screen_DisposeReleasesOtherEntriesAndCancelsPendingOperationsWhenPresenterThrows() {
            var prefab = CreatePrefab();
            try {
                var loader = new PrefabLoader(prefab);
                using var engine = new UIScreenEngine(loader, null);
                Drain(engine.LoadAsync<UIScreen, TestPresenter>(() => new TestPresenter { ThrowOnTerminate = true }), engine.Tick);
                Drain(engine.LoadAsync<UIScreen, FailingPresenter>(() => new FailingPresenter()), engine.Tick);
                var pending = engine.ShowAsync<FailingPresenter>();

                var error = Assert.Throws<AggregateException>(() => engine.Dispose());

                Assert.That(error.InnerExceptions, Has.Count.EqualTo(1));
                Assert.That(loader.UnloadCount, Is.EqualTo(2));
                Assert.That(pending.Status, Is.EqualTo(UniTaskStatus.Canceled));
                Assert.Throws<OperationCanceledException>(() => pending.GetAwaiter().GetResult());
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        [Test]
        public void Dialog_DisposeCancelsActiveAndQueuedRequestsWhenPresenterThrows() {
            var prefab = CreatePrefab();
            try {
                var loader = new PrefabLoader(prefab);
                using var engine = new UIDialogEngine(loader, null);
                var first = engine.ShowAsync<UIScreen, TestDialog, int, int>(() => new TestDialog { ThrowOnTerminate = true }, 1);
                var second = engine.ShowAsync<UIScreen, TestDialog, int, int>(() => new TestDialog(), 2);
                for (var i = 0; i < 12; i++) {
                    engine.Tick(0.016f);
                    engine.LateTick(0.016f);
                }

                Assert.That(loader.LoadCount, Is.EqualTo(2));
                var queued = engine.ShowAsync<UIScreen, TestDialog, int, int>(() => new TestDialog(), 3);
                var error = Assert.Throws<AggregateException>(() => engine.Dispose());

                Assert.That(error.InnerExceptions, Has.Count.EqualTo(1));
                Assert.That(loader.UnloadCount, Is.EqualTo(2));
                Assert.Throws<OperationCanceledException>(() => first.GetAwaiter().GetResult());
                Assert.Throws<OperationCanceledException>(() => second.GetAwaiter().GetResult());
                Assert.Throws<OperationCanceledException>(() => queued.GetAwaiter().GetResult());
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        /// <summary>
        /// View が Tick 中に自身を解放しても、他の View の更新と破棄が継続することを検証する
        /// </summary>
        [Test]
        public void Screen_ViewCanDisposeItselfDuringTick() {
            var prefab = CreatePrefab();
            var parent = new GameObject("Parent", typeof(RectTransform));
            try {
                var disposing = new GameObject("Disposing", typeof(RectTransform), typeof(TickProbeView));
                disposing.transform.SetParent(prefab.transform, false);
                var survivor = new GameObject("Survivor", typeof(RectTransform), typeof(TickProbeView));
                survivor.transform.SetParent(prefab.transform, false);
                using var engine = new UIScreenEngine(new PrefabLoader(prefab), parent.transform);
                Drain(engine.LoadAsync<UIScreen, TestPresenter>(() => new TestPresenter()), engine.Tick);
                Drain(engine.ShowAsync<TestPresenter>(immediate: true), engine.Tick);

                var probes = parent.GetComponentsInChildren<TickProbeView>();
                probes[0].DisposeOnTick = true;
                engine.Tick(0.016f);
                engine.LateTick(0.016f);
                engine.Tick(0.016f);

                Assert.That(probes[0].DisposeCount, Is.EqualTo(1));
                Assert.That(probes[0].TickCount, Is.EqualTo(1));
                Assert.That(probes[0].LateTickCount, Is.Zero);
                Assert.That(probes[1].TickCount, Is.EqualTo(2));
                Assert.That(probes[1].LateTickCount, Is.EqualTo(1));
                engine.Dispose();
                Assert.That(probes[1].DisposeCount, Is.EqualTo(1));
            }
            finally {
                Object.Destroy(parent);
                Object.Destroy(prefab);
            }
        }

        /// <summary>
        /// View の更新と廃棄を記録する
        /// </summary>
        private sealed class TickProbeView : UIView {
            /// <summary>通常更新で自身を廃棄するか</summary>
            public bool DisposeOnTick { get; set; }
            /// <summary>通常更新の回数</summary>
            public int TickCount { get; private set; }
            /// <summary>後更新の回数</summary>
            public int LateTickCount { get; private set; }
            /// <summary>廃棄の回数</summary>
            public int DisposeCount { get; private set; }

            /// <inheritdoc/>
            protected override void UpdateInternal(float deltaTime) {
                TickCount++;
                if (DisposeOnTick) {
                    ((IDisposable)this).Dispose();
                }
            }

            /// <inheritdoc/>
            protected override void LateUpdateInternal(float deltaTime) => LateTickCount++;

            /// <inheritdoc/>
            protected override void DisposeInternal() => DisposeCount++;
        }

        /// <summary>
        /// 表示開始時のスコープが終了演出の完了まで有効であることを検証する
        /// </summary>
        [Test]
        public void Screen_ShowScopeSurvivesUntilPostHide() {
            var prefab = new GameObject("ScreenPrefab", typeof(RectTransform), typeof(CanvasGroup), typeof(DeferredCloseScreen));
            try {
                using var engine = new UIScreenEngine(new PrefabLoader(prefab), null);
                var presenter = new ShowScopePresenter();
                Drain(engine.LoadAsync<DeferredCloseScreen, ShowScopePresenter>(() => presenter), engine.Tick);
                Drain(engine.ShowAsync<ShowScopePresenter>(immediate: true), engine.Tick);
                Assert.That(presenter.WasActiveOnPreShow, Is.False);
                var scope = presenter.ShowScope;
                Assert.That(scope.IsValid, Is.True);

                var hide = engine.HideAsync<ShowScopePresenter>();
                engine.Tick(0.016f);
                Assert.That(presenter.IsActive, Is.False);
                Assert.That(hide.Status, Is.EqualTo(UniTaskStatus.Pending));
                Assert.That(scope.IsValid, Is.True);

                Drain(hide, engine.Tick);
                Assert.That(presenter.ScopeWasValidDuringPostHide, Is.True);
                Assert.That(scope.IsValid, Is.False);
            }
            finally {
                Object.Destroy(prefab);
            }
        }

        /// <summary>
        /// 閉じる演出が1フレーム以上続くテスト用 Screen
        /// </summary>
        private sealed class DeferredCloseScreen : UIScreen {
            /// <inheritdoc/>
            protected override IEnumerator CloseRoutine(TransitionDirection direction, IScope scope) {
                yield return null;
            }
        }

        /// <summary>
        /// 表示スコープの有効期間を記録する Presenter
        /// </summary>
        private sealed class ShowScopePresenter : UIScreenPresenter<DeferredCloseScreen> {
            /// <inheritdoc/>
            public override string ScreenAssetId => "test";
            /// <summary>表示開始時に渡されたスコープ</summary>
            public IScope ShowScope { get; private set; }
            /// <summary>表示開始時に入力受付中だったか</summary>
            public bool WasActiveOnPreShow { get; private set; }
            /// <summary>非表示完了の処理中に表示スコープが有効だったか</summary>
            public bool ScopeWasValidDuringPostHide { get; private set; }

            /// <inheritdoc/>
            protected override void PreShow(IScope scope) {
                ShowScope = scope;
                WasActiveOnPreShow = IsActive;
            }

            /// <inheritdoc/>
            protected override void PostHide() => ScopeWasValidDuringPostHide = ShowScope.IsValid;
        }

        private sealed class FailingPresenter : UIScreenPresenter<UIScreen> {
            private bool _fail = true;
            public override string ScreenAssetId => "test";

            protected override void PreShow(IScope scope) {
                if (_fail) {
                    _fail = false;
                    throw new InvalidOperationException("Failed to show.");
                }
            }
        }

        private sealed class TestRoot : SessionNode {
        }

        private sealed class TestSession : SessionNode {
        }

        /// <summary>
        /// TestPresenter に対応する画面ノード
        /// </summary>
        public sealed class TestScreenNode : UIEngineScreenNode<TestPresenter> {
        }

        public sealed class TestPresenter : UIScreenPresenter<UIScreen> {
            public override string ScreenAssetId => "test";
            public UIPanel Panel { get; private set; }
            public TestPanelPresenter PanelPresenter { get; } = new();
            public int ActiveCount { get; private set; }
            public bool ThrowOnTerminate { get; set; }

            protected override void Terminate() {
                if (ThrowOnTerminate) {
                    throw new InvalidOperationException("Failed to terminate the screen presenter.");
                }
            }

            protected override IEnumerator InitializeRoutine(IScope scope) {
                Panel = View.GetComponentInChildren<UIPanel>(true);
                if (Panel != null) {
                    yield return AddPanelPresenter(Panel, PanelPresenter);
                }
            }

            protected override void Activate(IScope scope) => ActiveCount++;
        }

        public sealed class TestPanelPresenter : UIPanelPresenter<UIPanel> {
        }

        /// <summary>
        /// 重ね表示する通常画面用の Presenter
        /// </summary>
        private sealed class OverlayPresenter : UIScreenPresenter<UIScreen> {
            /// <inheritdoc/>
            public override string ScreenAssetId => "test";
        }

        private sealed class TestDialog : UIDialogPresenter<UIScreen, int, int> {
            public override string ScreenAssetId => "test";
            public bool ThrowOnTerminate { get; set; }
            /// <summary>表示直前に Presenter に設定された描画順</summary>
            public int SortingOrderAtPreShow { get; private set; }

            public void Accept() => Complete(Parameter);

            /// <inheritdoc/>
            protected override void PreShow(IScope scope) => SortingOrderAtPreShow = SortingOrder;

            protected override void Terminate() {
                if (ThrowOnTerminate) {
                    throw new InvalidOperationException("Failed to terminate the dialog presenter.");
                }
            }
        }

        private sealed class PrefabLoader : IUIScreenPrefabLoader {
            private readonly GameObject _prefab;
            public int LoadCount { get; private set; }
            public int UnloadCount { get; private set; }
            public UniTaskCompletionSource<GameObject> PendingLoad { get; set; }

            public PrefabLoader(GameObject prefab) => _prefab = prefab;

            public UniTask<GameObject> LoadAsync(string assetId, CancellationToken cancellationToken) {
                LoadCount++;
                return PendingLoad?.Task ?? UniTask.FromResult(_prefab);
            }

            public void Unload(string assetId) => UnloadCount++;
        }

        private static GameObject CreatePrefab() {
            return new GameObject("ScreenPrefab", typeof(RectTransform), typeof(CanvasGroup), typeof(UIScreen), typeof(Canvas));
        }

        private static void Drain(UniTask operation, Action<float> tick) {
            for (var i = 0; i < 20 && operation.Status == UniTaskStatus.Pending; i++) {
                tick(0.016f);
            }

            Assert.That(operation.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            operation.GetAwaiter().GetResult();
        }
    }
}
