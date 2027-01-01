using System;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// 一回分のアクション表示の更新と終了
    /// </summary>
    public interface IActionState {
        /// <summary>
        /// 表示を更新する
        /// </summary>
        /// <param name="deltaTime">表示の経過時間</param>
        /// <returns>表示が完了した場合はtrue</returns>
        bool Tick(float deltaTime);

        /// <summary>
        /// 表示を終了する
        /// </summary>
        /// <param name="result">再生の終了理由</param>
        void Exit(ActionPlaybackResult result);
    }

    /// <summary>
    /// 型付き引数で開始するアクション表示
    /// </summary>
    public interface IActionState<TArgs> : IActionState {
        /// <summary>
        /// 表示を開始する
        /// </summary>
        /// <param name="args">今回の表示に使う引数</param>
        void Enter(TArgs args);
    }

    /// <summary>
    /// 引数なしで開始するアクション表示
    /// </summary>
    public interface IParameterlessActionState : IActionState<ValueTuple> {
        /// <summary>
        /// 表示を開始する
        /// </summary>
        void Enter();

        /// <inheritdoc/>
        void IActionState<ValueTuple>.Enter(ValueTuple args) => Enter();
    }
}
