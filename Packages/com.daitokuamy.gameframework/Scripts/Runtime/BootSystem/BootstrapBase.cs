using System;
using System.Collections;
using GameFramework.NavigationSystem;
using UnityEngine;
#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.BootSystem {
    /// <summary>
    /// 起動とリブートを管理する基底クラス
    /// </summary>
    public abstract class BootstrapBase : MonoBehaviour {
        private DisposableScope _globalScope;
        private UpdateScheduler _updateScheduler;

        /// <summary>アプリの終了まで保持するスコープ</summary>
        protected IScope GlobalScope => _globalScope;
        /// <summary>アプリ全体の更新スケジューラー</summary>
        protected UpdateScheduler Scheduler => _updateScheduler;
#if USE_VCONTAINER
        /// <summary>アプリの終了まで保持するルート Resolver</summary>
        protected IObjectResolver GlobalResolver { get; private set; }
#else
        /// <summary>アプリの終了まで保持するルート Resolver</summary>
        protected IServiceResolver GlobalResolver { get; private set; }
#endif
        /// <summary>アプリ全体のナビゲーションエンジン</summary>
        protected NavigationEngine Navigation { get; private set; }
        /// <summary>Starter の引数が省略された場合の遷移先</summary>
        protected internal virtual int DefaultNodeId => NavigationEngine.InvalidNodeId;
        /// <summary>更新スケジューラーでナビゲーションを更新する順序</summary>
        protected virtual int NavigationUpdateOrder => 0;
        /// <summary>起動またはリブートの処理中か</summary>
        protected bool IsWarming { get; private set; }

        /// <summary>
        /// 更新スケジューラーのフレーム更新を実行
        /// </summary>
        private void Update() => _updateScheduler?.Update();
        /// <summary>
        /// 更新スケジューラーのフレーム後半の更新を実行
        /// </summary>
        private void LateUpdate() => _updateScheduler?.LateUpdate();
        /// <summary>
        /// 更新スケジューラーの固定間隔更新を実行
        /// </summary>
        private void FixedUpdate() => _updateScheduler?.FixedUpdate();
        /// <summary>
        /// ブートストラップの破棄時にアプリのスコープを解放する
        /// </summary>
        protected virtual void OnDestroy() {
            _globalScope?.Dispose();
        }

        /// <summary>
        /// グローバルスコープの生成後に、起動前の処理を実行
        /// </summary>
        /// <param name="args">ゲーム固有の引数</param>
        protected virtual void PreStartInternal(object[] args) {}
        /// <summary>
        /// ナビゲーションを構築して開始ノードへ遷移
        /// </summary>
        /// <param name="nodeId">起動時の開始ノード ID</param>
        /// <param name="setupAction">開始ノードのセットアップ処理</param>
        /// <param name="customArguments">ゲーム固有の準備処理に渡す引数</param>
        protected virtual IEnumerator StartRoutineInternal(int nodeId, Action<ScreenNode> setupAction, object[] customArguments) {
            BuildNavigation();
            yield return PrepareForStartRoutine(customArguments);
            var transition = TransitionToStartNode(nodeId, setupAction, customArguments);
            yield return transition;
            if (transition.Exception is { } exception) {
                throw exception;
            }
        }
        /// <summary>
        /// アプリの開始ノードへ遷移する
        /// </summary>
        /// <param name="nodeId">開始ノード ID</param>
        /// <param name="setupAction">開始画面のセットアップ処理</param>
        /// <param name="customArguments">ゲーム固有の起動引数</param>
        protected virtual TransitionHandle<INavNode> TransitionToStartNode(int nodeId, Action<ScreenNode> setupAction, object[] customArguments) =>
            Navigation.TransitionTo(nodeId, setupAction);

        /// <summary>
        /// 初回遷移の完了後に処理を実行
        /// </summary>
        /// <param name="args">ゲーム固有の引数</param>
        protected virtual void PostStartInternal(object[] args) {}
        /// <summary>
        /// リブートの準備を始める前に処理を実行
        /// </summary>
        /// <param name="args">ゲーム固有の引数</param>
        protected virtual void PreRebootInternal(object[] args) {}
        /// <summary>
        /// ルートからセッションを再構築して開始ノードへ遷移
        /// </summary>
        /// <param name="nodeId">リブート後の開始ノード ID</param>
        /// <param name="setupAction">開始ノードのセットアップ処理</param>
        /// <param name="customArguments">ゲーム固有の準備処理に渡す引数</param>
        protected virtual IEnumerator RebootRoutineInternal(int nodeId, Action<ScreenNode> setupAction, object[] customArguments) {
            yield return PrepareForRebootRoutine(customArguments);
            var transition = Navigation.TransitionTo(nodeId, setupAction, new NavigationTransitionOptions(refresh: true),
                effects: GetRebootEffects());
            yield return transition;
            if (transition.Exception is { } exception) {
                throw exception;
            }
        }
        /// <summary>
        /// リブート遷移の完了後に処理を実行
        /// </summary>
        /// <param name="args">ゲーム固有の引数</param>
        protected virtual void PostRebootInternal(object[] args) {}
#if USE_VCONTAINER
        /// <summary>
        /// アプリ全体で保持するサービスを登録する
        /// </summary>
        /// <param name="builder">グローバルサービスの登録先</param>
        protected virtual void ConfigureGlobalServices(IContainerBuilder builder) {}
#else
        /// <summary>
        /// アプリ全体で保持するサービスを登録する
        /// </summary>
        /// <param name="registry">グローバルサービスの登録先</param>
        protected virtual void ConfigureGlobalServices(IServiceRegistry registry) {}
#endif
        /// <summary>
        /// セッション階層とルーターを設定する
        /// </summary>
        /// <param name="builder">セッション階層とルーターの設定先</param>
        protected virtual void ConfigureNavigation(NavigationEngineBuilder builder) {}
        /// <summary>
        /// サービスとナビゲーションの構築後、初回遷移前に必要な準備を行う
        /// </summary>
        /// <param name="customArguments">ゲーム固有の準備処理に渡された引数</param>
        protected virtual IEnumerator PrepareForStartRoutine(object[] customArguments) {
            yield break;
        }
        /// <summary>
        /// 現在のセッションを解放する前にリブートの準備を行う
        /// </summary>
        /// <param name="customArguments">ゲーム固有の準備処理に渡された引数</param>
        protected virtual IEnumerator PrepareForRebootRoutine(object[] customArguments) {
            yield break;
        }
        /// <summary>
        /// リブート中も生存する Boot シーンのインスタンスを使う遷移演出を取得する
        /// </summary>
        protected virtual ITransitionEffect[] GetRebootEffects() => Array.Empty<ITransitionEffect>();

        /// <summary>
        /// 初回起動を実行
        /// </summary>
        /// <param name="nodeId">起動時の開始ノード ID</param>
        /// <param name="setupAction">開始ノードのセットアップ処理</param>
        /// <param name="customArguments">ゲーム固有の準備処理に渡す引数</param>
        internal IEnumerator StartRoutine(int nodeId, Action<ScreenNode> setupAction, object[] customArguments) {
            IsWarming = true;
            try {
                if (_globalScope == null) {
                    _globalScope = new DisposableScope();
                    _updateScheduler = new UpdateScheduler().RegisterTo(_globalScope);
                }

                PreStartInternal(customArguments);
                yield return StartRoutineInternal(nodeId, setupAction, customArguments);
                PostStartInternal(customArguments);
            }
            finally {
                IsWarming = false;
            }
        }
        /// <summary>
        /// リブートを実行
        /// </summary>
        /// <param name="nodeId">リブート後の開始ノード ID</param>
        /// <param name="setupAction">開始ノードのセットアップ処理</param>
        /// <param name="customArguments">ゲーム固有の準備処理に渡す引数</param>
        internal IEnumerator RebootRoutine(int nodeId, Action<ScreenNode> setupAction, object[] customArguments) {
            IsWarming = true;
            try {
                PreRebootInternal(customArguments);
                yield return RebootRoutineInternal(nodeId, setupAction, customArguments);
                PostRebootInternal(customArguments);
            }
            finally {
                IsWarming = false;
            }
        }
        /// <summary>
        /// 起動またはリブートの処理中フラグを設定
        /// </summary>
        internal void SetWarning(bool warming) {
            IsWarming = warming;
        }

        /// <summary>
        /// ルート Resolver とナビゲーションエンジンを構築
        /// </summary>
        private void BuildNavigation() {
#if USE_VCONTAINER
            var containerBuilder = new ContainerBuilder();
            containerBuilder.RegisterInstance(Scheduler);
            ConfigureGlobalServices(containerBuilder);
            GlobalResolver = containerBuilder.Build().RegisterTo(GlobalScope);
#else
            var container = new ServiceContainer().RegisterTo(GlobalScope);
            container.RegisterInstance(Scheduler);
            ConfigureGlobalServices(container);
            container.Seal();
            GlobalResolver = container;
#endif
            var navigationBuilder = NavigationEngineBuilder.Create();
            ConfigureNavigation(navigationBuilder);
            Navigation = navigationBuilder.Build(GlobalResolver).RegisterTo(GlobalScope);
            Scheduler.RegisterUpdate(NavigationUpdateOrder, Navigation.Tick).RegisterTo(GlobalScope);
        }
    }
}
