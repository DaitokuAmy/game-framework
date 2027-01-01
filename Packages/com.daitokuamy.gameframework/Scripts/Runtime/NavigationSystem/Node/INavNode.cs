using System.Collections;
using System.Collections.Generic;

#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// ナビゲーションシステムで遷移されるノードの基本インターフェース
    /// </summary>
    public interface INavNode {
        /// <summary>Loadを並列で実行可能か</summary>
        bool IsParallelLoading { get; }
        /// <summary>識別Id</summary>
        int NodeId { get; }
        /// <summary>親として設定されているノード</summary>
        INavNode Parent { get; }
        /// <summary>親として持っている子のリスト</summary>
        IReadOnlyList<INavNode> Children { get; }
        /// <summary>アクティブ状態</summary>
        bool IsActive { get; }
        /// <summary>所属するコンテナの Resolver</summary>
#if USE_VCONTAINER
        IObjectResolver Resolver { get; }
#else
        IServiceResolver Resolver { get; }
#endif

        /// <summary>
        /// フォーカスの設定
        /// </summary>
        /// <param name="focus">フォーカス状態</param>
        void SetFocus(bool focus);

        /// <summary>
        /// 遷移方法を上書きする場合の処理
        /// </summary>
        /// <param name="nextNode">遷移先のNode</param>
        /// <param name="transition">現在の遷移方式</param>
        ITransition OverrideTransition(INavNode nextNode, ITransition transition);

        /// <summary>
        /// ノードの ID と構造上の親を設定する
        /// </summary>
        /// <param name="nodeId">設定するノード ID</param>
        /// <param name="parent">構造上の親ノード。親を持たない場合は null</param>
        void Setup(int nodeId, INavNode parent);

        /// <summary>
        /// スタンバイ処理
        /// </summary>
        /// <param name="engine">Navigation制御用エンジン</param>
        void Standby(NavigationEngine engine);

        /// <summary>
        /// 読み込み処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        IEnumerator LoadRoutine(TransitionHandle<INavNode> handle);

        /// <summary>
        /// 初期化処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle);

        /// <summary>
        /// アクティブ化処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        void Activate(TransitionHandle<INavNode> handle);

        /// <summary>
        /// アクティブ状態に関係なく常時呼ばれる更新
        /// </summary>
        void UpdateAlways();

        /// <summary>
        /// アクティブ状態のときだけ呼ばれる更新
        /// </summary>
        void Update();

        /// <summary>
        /// 非アクティブ化処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        void Deactivate(TransitionHandle<INavNode> handle);

        /// <summary>
        /// 終了処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        void Terminate(TransitionHandle<INavNode> handle);

        /// <summary>
        /// アンロード処理
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        void Unload(TransitionHandle<INavNode> handle);

        /// <summary>
        /// 解放処理
        /// </summary>
        void Release();

        /// <summary>
        /// Release 状態になるまで安全に強制終了する
        /// </summary>
        /// <param name="handle">遷移ハンドル</param>
        void Shutdown(TransitionHandle<INavNode> handle);
    }
}
